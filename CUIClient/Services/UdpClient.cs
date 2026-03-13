using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using SpiderMSG.Protocol;

namespace SpiderMSG.Services;

public class SpiderUdpClient : IDisposable
{
    private readonly UdpClient _udp;
    private readonly IPEndPoint _csEndpoint;
    private readonly IPEndPoint _vsEndpoint;
    private readonly JsonSerializerOptions _json;
    
    private string _publicKey;
    private string? _csSession;
    private string? _vsSession;
    private string? _userId;

    public SpiderUdpClient(string csIp, int csPort, string vsIp, int vsPort, string publicKey)
    {
        _publicKey = publicKey?.Trim() ?? throw new ArgumentException("PublicKey required");
        _csEndpoint = new IPEndPoint(IPAddress.Parse(csIp.Trim()), csPort);
        _vsEndpoint = new IPEndPoint(IPAddress.Parse(vsIp.Trim()), vsPort);
        
        _udp = new UdpClient();
        
        _json = new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            WriteIndented = false
        };
    }

    // ✅ ОТПРАВКА + ПОЛУЧЕНИЕ
    private Response? SendAndReceive(IPEndPoint endpoint, object request, int timeoutMs = 5000)
    {
        try
        {
            var json = JsonSerializer.Serialize(request, _json);
            var bytes = Encoding.UTF8.GetBytes(json);
            
            _udp.Send(bytes, bytes.Length, endpoint);
            
            _udp.Client.ReceiveTimeout = timeoutMs;
            var result = _udp.Receive(ref endpoint);
            var responseJson = Encoding.UTF8.GetString(result);
            
            return JsonSerializer.Deserialize<Response>(responseJson, _json);
        }
        catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
        {
            return null;
        }
        catch
        {
            return null;
        }
    }

    // ✅ ОБЁРТКИ ДЛЯ CS И VS
    private Response? SendToCSAsync(object request) => SendAndReceive(_csEndpoint, request);
    private Response? SendToVSAsync(object request) => SendAndReceive(_vsEndpoint, request);

    // ════════════════════════════════════════════════════════
    // CS МЕТОДЫ
    // ════════════════════════════════════════════════════════

    public async Task<string?> LoginAsync(string username, string password)
    {
        var body = JsonSerializer.Serialize(new LoginRequest(username, password), _json);
        var request = new Request(_publicKey, RequestMethod.Login, body);
        var response = await Task.Run(() => SendToCSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            _csSession = response.Body;
            return _csSession;
        }
        return null;
    }

    public async Task<PublicAccount?> LoadDataAsync(string userId)
    {
        if (string.IsNullOrEmpty(_csSession)) return null;
        var body = JsonSerializer.Serialize(userId, _json);
        var request = new Request(_publicKey, RequestMethod.LoadData, body);
        var response = await Task.Run(() => SendToCSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
            return JsonSerializer.Deserialize<PublicAccount>(response.Body, _json);
        return null;
    }

    public async Task<string?> AcceptLoadRequestAsync(AcceptType type)
    {
        if (string.IsNullOrEmpty(_csSession)) return null;
        
        var body = JsonSerializer.Serialize(new AcceptLoadRequest(_csSession, type), _json);
        var request = new Request(_publicKey, RequestMethod.AcceptLoadRequest, body);
        var response = await Task.Run(() => SendToCSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            _userId = response.Body;
            return _userId;
        }
        return null;
    }

    public string? GetUserId() => _userId;

    public async Task<bool> UpdateProfileAsync(string newUsername, string? description = null)
    {
        if (string.IsNullOrEmpty(_csSession)) return false;
        var body = JsonSerializer.Serialize(new { Username = newUsername, Description = description }, _json);
        var request = new Request(_publicKey, RequestMethod.ChangeSettings, body);
        var response = await Task.Run(() => SendToCSAsync(request));
        return response?.Code == ResponseStatusCode.Ok;
    }

    public async Task<List<string>?> SearchUsersAsync(string query)
    {
        if (string.IsNullOrEmpty(_csSession)) return null;
        var body = JsonSerializer.Serialize(new { Query = query }, _json);
        var request = new Request(_publicKey, RequestMethod.LoadData, body);
        var response = await Task.Run(() => SendToCSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
            return JsonSerializer.Deserialize<List<string>>(response.Body, _json);
        return null;
    }

    // ════════════════════════════════════════════════════════
    // VS МЕТОДЫ
    // ════════════════════════════════════════════════════════

    public async Task<string?> RegisterVSAsync()
    {
        if (string.IsNullOrEmpty(_userId)) return null;
        
        var body = JsonSerializer.Serialize(new VSRegisterRequest(
            _csEndpoint.Address.ToString(),
            _csEndpoint.Port,
            _userId
        ), _json);
        
        var request = new RequestVs(_publicKey, RequestVsMethod.Register, body);
        var response = await Task.Run(() => SendToVSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            _vsSession = response.Body;
            return _vsSession;
        }
        return null;
    }

    public async Task<CreateChatResponse?> CreateChatAsync(ChatSettings settings)
    {
        if (string.IsNullOrEmpty(_vsSession)) 
        {
            return null;
        }
        
        // ✅ 1. Создаём ChatSettings (если picture null, заменяем на empty array)
        var chatSettings = new ChatSettings(
            settings.Name,
            settings.Description ?? "",
            settings.Picture ?? new byte[0]
        );
        
        // ✅ 2. Создаём CreateChatRequest с сессией
        var createChatRequest = new CreateChatRequest(_vsSession, chatSettings);
        
        // ✅ 3. Сериализуем CreateChatRequest в JSON строку
        var body = JsonSerializer.Serialize(createChatRequest, _json);
        
        // ✅ 4. Создаём RequestVs с JSON строкой в Body
        var request = new RequestVs(_publicKey, RequestVsMethod.CreateChat, body);
        
        // ✅ 5. Отправляем
        var response = await Task.Run(() => SendToVSAsync(request));
        
        // ✅ 6. Проверяем ответ
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            return JsonSerializer.Deserialize<CreateChatResponse>(response.Body, _json);
        }
        
        return null;
    }

    public async Task<string?> ConnectChatAsync(string connectionString)
    {
        if (string.IsNullOrEmpty(_vsSession))
        {
            // ❌ КРИТИЧНО: vsSession пустой
            return null;
        }
        
        if (string.IsNullOrEmpty(connectionString))
        {
            // ❌ КРИТИЧНО: connectionString пустой
            return null;
        }
        
        // ✅ Формируем запрос
        var body = JsonSerializer.Serialize(new ConnectChatSettings(_vsSession, connectionString), _json);
        var request = new RequestVs(_publicKey, RequestVsMethod.ConnectChat, body);
        
        // ✅ Отправляем
        var response = await Task.Run(() => SendToVSAsync(request));
        
        // ✅ Проверяем ответ
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            return response.Body;  // Возвращаем chatId
        }
        
        return null;
    }
    public async Task<List<Update>?> GetUpdatesAsync(string? chatId = null)
    {
        if (string.IsNullOrEmpty(_vsSession))
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ❌ GetUpdates: vsSession пустой\n");
            return new List<Update>();
        }

        var body = chatId != null 
            ? JsonSerializer.Serialize(chatId, _json)
            : "{}";
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📤 GetUpdates Request: {body}\n");
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📤 GetUpdates SessionKey: {_vsSession.Substring(0, 20)}...\n");
        
        var request = new RequestVs(_publicKey, RequestVsMethod.Update, body);
        var response = await Task.Run(() => SendToVSAsync(request));
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📥 GetUpdates Response: Code={response?.Code}, Body='{response?.Body}'\n");
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
        {
            try
            {
                var updates = JsonSerializer.Deserialize<List<Update>>(response.Body, _json);
                File.AppendAllText("/tmp/spider_debug.log", 
                    $"[{DateTime.Now:HH:mm:ss}] ✅ Распаковано {updates?.Count ?? 0} обновлений\n");
                
                
                return updates;
            }
            catch (Exception ex)
            {
                File.AppendAllText("/tmp/spider_debug.log", 
                    $"[{DateTime.Now:HH:mm:ss}] ❌ Ошибка десериализации: {ex.Message}\n");
                return new List<Update>();
            }
        }
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] ⚠️ Пустой ответ или ошибка\n");
        return new List<Update>();
    }

    public async Task<bool> SendMsgAsync(string chatId, byte[] encryptedMessage)
    {
        if (string.IsNullOrEmpty(_vsSession))
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ❌ SendMsg: vsSession is NULL\n");
            return false;
        }
        
        if (string.IsNullOrEmpty(chatId))
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ❌ SendMsg: chatId is NULL\n");
            return false;
        }
        
        // ✅ SendMsgSettings уже содержит SessionKey внутри
        var settings = new SendMsgSettings(_vsSession, chatId, encryptedMessage);
        var body = JsonSerializer.Serialize(settings, _json);
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📤 SendMsg Body (first 100): {body.Substring(0, Math.Min(100, body.Length))}...\n");
        
        var request = new RequestVs(_publicKey, RequestVsMethod.SendMsg, body);
        var response = await Task.Run(() => SendToVSAsync(request));
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] 📥 SendMsg Response: Code={response?.Code}, Body='{response?.Body}'\n");
        
        if (response?.Code == ResponseStatusCode.Ok)
        {
            File.AppendAllText("/tmp/spider_debug.log", 
                $"[{DateTime.Now:HH:mm:ss}] ✅ Message sent successfully\n");
            return true;
        }
        
        File.AppendAllText("/tmp/spider_debug.log", 
            $"[{DateTime.Now:HH:mm:ss}] ❌ Message failed: {response?.Body}\n");
        return false;
    }

    public async Task<bool> LeaveChatAsync(string chatId)
    {
        if (string.IsNullOrEmpty(_vsSession)) return false;
        var body = JsonSerializer.Serialize(new { ChatId = chatId }, _json);
        var request = new RequestVs(_publicKey, RequestVsMethod.LeaveChat, body);
        var response = await Task.Run(() => SendToVSAsync(request));
        return response?.Code == ResponseStatusCode.Ok;
    }

    public async Task<List<string>?> GetChatParticipantsAsync(string chatId)
    {
        if (string.IsNullOrEmpty(_vsSession)) return null;
        var body = JsonSerializer.Serialize(new { ChatId = chatId }, _json);
        var request = new RequestVs(_publicKey, RequestVsMethod.Update, body);
        var response = await Task.Run(() => SendToVSAsync(request));
        
        if (response?.Code == ResponseStatusCode.Ok && !string.IsNullOrEmpty(response.Body))
            return JsonSerializer.Deserialize<List<string>>(response.Body, _json);
        return null;
    }

    // ════════════════════════════════════════════════════════
    // УТИЛИТЫ
    // ════════════════════════════════════════════════════════

    public void SetCssession(string key) => _csSession = key;
    public void SetVssession(string key) => _vsSession = key;
    public string? GetCssession() => _csSession;
    public string? GetVssession() => _vsSession;

    public void Dispose()
    {
        _udp.Close();
        _udp.Dispose();
    }
}