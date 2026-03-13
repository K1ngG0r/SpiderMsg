using System.Text;
using System.Text.Json;
using Shared;
using Database;
using System.Net;
using System.Net.Sockets;
using Microsoft.VisualBasic;
using Microsoft.EntityFrameworkCore;

namespace Server;

public class MessageHandler
{
    private string _PublicKey { get; set; }

    private SessionManager _sessionManager;

    private AuthService _authService = new AuthService();

    public MessageHandler()
    {
        ApplicationDbContext context = new ApplicationDbContext();

        _PublicKey = "asa";

        //Определяем менеджеры и сервисы
        _sessionManager = new SessionManager();
        
        // Создаем БД если не существует
        context.Database.EnsureCreated();
        
        // Загружаем пользователей ИЗ БДl
        
        Console.WriteLine($"Загружено {context.Accounts.Count()} пользователей из БД");
        try
        {
            foreach(var acc in context.Accounts)
            {
                Console.WriteLine($"{acc.UserName}");
            }
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
        }
    } 

    public async Task<Response> RequestHandler(byte[] requestBytes, CancellationToken cancellationToken)
    {
        var requestString = Encoding.UTF8.GetString(requestBytes);
        Console.WriteLine(requestString); 
        var request = JsonSerializer.Deserialize<Request>(requestString);

        Response response = request!.Method switch
        {
            RequestMethod.Register => await Register(request.Body),
            RequestMethod.CreateChat => await CreateChat(request.Body),
            RequestMethod.ConnectChat => await ConnectChat(request.Body),
            RequestMethod.SendMsg => await SendMsg(request.Body),
            RequestMethod.Update => await Update(request.Body),
            RequestMethod.LeaveChat => await LeaveChat(request.Body),
            RequestMethod.GetPublicKey => await GetPublicKey(),
            _ => new Response( ResponseStatusCode.Failed, "Команда не распознана")
        };

        return response;
    }

    private async Task<Response>Register(string body)
    {
        Console.WriteLine("Запустил Register!");
        
        ApplicationDbContext context = new ApplicationDbContext();
        try
        {
            var settings = JsonSerializer.Deserialize<VSRegisterRequest>(body);
            
            var serverEndPoint = new IPEndPoint(IPAddress.Parse(settings!.ServerIp), settings.ServerPort);

            var user = await LoadAcc(settings.AccountId!, serverEndPoint);

            string? ssk = await  _authService.LoginAsync(context, _sessionManager, user);

            return new Response(ResponseStatusCode.Ok, ssk!);
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return new Response(ResponseStatusCode.Failed, ex.Message); 
        }
        finally
        {
            context?.Dispose();
        }
    }

    private async Task<Response>CreateChat(string body)
    {       
        Console.WriteLine("Запустил CreateChat!");

        ApplicationDbContext context = new ApplicationDbContext();
        try
        {
            var settings = JsonSerializer.Deserialize<CreateChatRequest>(body);
            var user = await _authService.GetAccountBySessionKey(context, _sessionManager,settings!.SessionKey);

            if(user == null)
                return new Response(ResponseStatusCode.Failed, $"Unknown ssk: {settings!.SessionKey}");  

            string connectionString = _GenerateRandomString(); 

            var chat = context.Chats.Add(new Chat()
            {
                Settings = settings!.Settings,
                ConnectionString = connectionString 
            }).Entity;
            
            await chat.AddUserAsync(context, user, Role.Creator);

            Console.WriteLine("PENFNFPOFJ");
            context.SaveChanges();
            
            Console.WriteLine(context.Chats.Count());

            Console.WriteLine($"Создал чат: {chat.Id}");

            var responseStr = JsonSerializer.Serialize(new CreateChatResponse(chat.Id.ToString(), connectionString));

            return new Response(ResponseStatusCode.Ok, responseStr);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"Unexpected error in CreateChat: {ex.Message}");
            Console.WriteLine($"Full Stack Trace: {ex.StackTrace}");
            return new Response(ResponseStatusCode.Failed, ex.Message); 
        }
        finally
        {
            context?.Dispose();
        }
    }

    private async Task<Response>ConnectChat(string body)
    {
        int maxRetries = 3; // Максимальное количество попыток
        int attempt = 0;

        while (attempt < maxRetries)
        {
            attempt++;
            // Создаём НОВЫЙ контекст для этой попытки
            using var context = new ApplicationDbContext();

            try
            {
                Console.WriteLine($"ConnectChat attempt {attempt}. Context HashCode: {context.GetHashCode()}");

                var settings = JsonSerializer.Deserialize<ConnectChatSettings>(body);
                if (settings?.SessionKey == null || settings.Connectionstring == null)
                {
                    return new Response(ResponseStatusCode.Failed, "Invalid input data.");
                }

                var user = await _authService.GetAccountBySessionKey(context, _sessionManager, settings.SessionKey);
                if (user == null)
                {
                    return new Response(ResponseStatusCode.Failed, $"Unknown ssk: {settings.SessionKey}");
                }

                var chat = await context.Chats.FirstOrDefaultAsync(x => x.ConnectionString == settings.Connectionstring);
                if (chat == null)
                {
                    return new Response(ResponseStatusCode.Failed, "Chat not found.");
                }

                await chat.AddUserAsync(context, user, Role.Member);

                await context.SaveChangesAsync(); // <-- Тут может быть SqliteException 1555, если уникальный индекс нарушится вне AddUserAsync

                Console.WriteLine($"Подключил к чату: {chat.Id}");
                return new Response(ResponseStatusCode.Ok, chat.Id.ToString());
            }
            // *** НОВЫЙ блок catch для InvalidOperationException из AddUserAsync ***
            catch (InvalidOperationException ex) when (ex.Message.Contains("already exists in chat")) // Проверяем сообщение, чтобы быть уверенным
            {
                Console.WriteLine($"Logic check prevented duplicate (attempt {attempt}): {ex.Message}");
                // Возвращаем осмысленный ответ клиенту
                return new Response(ResponseStatusCode.Failed, ex.Message); // Или просто "User already in chat"
            }
            // *** Старые блоки catch ***
            catch (Microsoft.EntityFrameworkCore.DbUpdateConcurrencyException ex)
            {
                Console.WriteLine($"DbUpdateConcurrencyException in ConnectChat (attempt {attempt}): {ex.Message}");
                var innerEx = ex.InnerException;
                while (innerEx != null)
                {
                    if (innerEx is Microsoft.Data.Sqlite.SqliteException sqliteEx && sqliteEx.SqliteExtendedErrorCode == 1555) // SQLITE_CONSTRAINT_UNIQUE
                    {
                        Console.WriteLine($"Caught underlying SqliteException (1555) wrapped in DbUpdateConcurrencyException: {sqliteEx.Message}");
                        return new Response(ResponseStatusCode.Failed, "User already exists in this chat (database constraint).");
                    }
                    innerEx = innerEx.InnerException;
                }

                if (attempt >= maxRetries)
                {
                    Console.WriteLine("Max retries reached for DbUpdateConcurrencyException (not unique constraint) in ConnectChat.");
                    return new Response(ResponseStatusCode.Failed, "A concurrency conflict occurred too many times. Please try again later.");
                }
                Console.WriteLine($"DbUpdateConcurrencyException (not unique constraint) on attempt {attempt}, retrying...");
            }
            catch (Microsoft.Data.Sqlite.SqliteException ex) when (ex.SqliteExtendedErrorCode == 1555) // SQLITE_CONSTRAINT_UNIQUE
            {
                Console.WriteLine($"Database unique constraint violation in ConnectChat (attempt {attempt}): {ex.Message}");
                return new Response(ResponseStatusCode.Failed, "User already exists in this chat (database constraint).");
            }

            catch (Exception ex)
            {
                Console.WriteLine($"Unexpected error in ConnectChat (attempt {attempt}): {ex.Message}");
                Console.WriteLine($"Full Stack Trace: {ex.StackTrace}");
                return new Response(ResponseStatusCode.Failed, "An internal error occurred.");
            }
        }

        // Сюда мы попадём, если maxRetries будет исчерпан для настоящего DbUpdateConcurrencyException
        return new Response(ResponseStatusCode.Failed, "Failed to connect after retries.");
    }

    private async Task<Response>SendMsg(string body)
    {
        Console.WriteLine("Запустил SendMsg!");

        ApplicationDbContext context = new ApplicationDbContext();
        try
        {
            var settings = JsonSerializer.Deserialize<SendMsgSettings>(body);
            if (settings?.SessionKey == null || settings.ChatId == null || settings.Message == null)
            {
                return new Response(ResponseStatusCode.Failed, "Invalid input data (missing SessionKey, ChatId, or Message).");
            }

            var user = await _authService.GetAccountBySessionKey(context, _sessionManager, settings.SessionKey);
            if(user == null)
            {
                return new Response(ResponseStatusCode.Failed, $"Unknown ssk: {settings.SessionKey}");
            }

            if (!Guid.TryParse(settings.ChatId, out Guid chatId))
            {
                return new Response(ResponseStatusCode.Failed, "Invalid ChatId format.");
            }

            // Загружаем чат с его участниками и их аккаунтами (включая UnreadUpdates)
            var chat = await context.Chats
                .Include(c => c.Members)
                    .ThenInclude(cm => cm.Account)
                        .ThenInclude(a => a.UnreadUpdates) // Подгружаем UnreadUpdates аккаунтов
                .FirstOrDefaultAsync(x => x.Id == chatId);

            if (chat == null)
            {
                return new Response(ResponseStatusCode.Failed, $"Chat with Id {settings.ChatId} not found.");
            }

            var msg = new Message
            {
                SenderId = user.Id, // Устанавливаем FK отправителя
                ChatId = chat.Id, // Устанавливаем FK чата
                Content = settings.Message,
                PublicSender = new PublicAccount
                (
                    user.UserName,
                    user.ProfilePicture,
                    user.Description,
                    user.PublicKey
                ),
            };

            // Добавляем сообщение в контекст (в таблицу Messages)
            context.Messages.Add(msg);

            // Для каждого участника чата (получателя), кроме отправителя, добавляем сообщение в его UnreadUpdates
            foreach (var memberChat in chat.Members)
            {
                if (memberChat.Account.Id != user.Id) // Пропускаем отправителя
                {
                    // Убедимся, что UnreadUpdates инициализированы (это должно быть в Account.cs)
                    if (memberChat.Account.UnreadUpdates == null)
                    {
                        memberChat.Account.UnreadUpdates = new List<Message>();
                    }
                    // Добавляем сообщение в список непрочитанных *для получателя*
                    memberChat.Account.UnreadUpdates.Add(msg);
                }
            }

            await context.SaveChangesAsync(); // Сохраняем сообщение и изменения в UnreadUpdates

            Console.WriteLine($"Добавил coo в чат: {chat.Id}");

            return new Response(ResponseStatusCode.Ok, "");
        }
        catch(Exception ex)
        {
            Console.WriteLine($"Error in SendMsg: {ex.Message}");
            if (ex.InnerException != null)
            {
                Console.WriteLine($"Inner Exception in SendMsg: {ex.InnerException.Message}");
            }
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            return new Response(ResponseStatusCode.Failed, "An internal error occurred while sending the message.");
        }
        finally
        {
            context?.Dispose();
        }
    }

    private async Task<Response>Update(string body)
    {
        Console.WriteLine("Запустил Update!");

        ApplicationDbContext context = new ApplicationDbContext();
        try
        {
            var user = await _authService.GetAccountBySessionKey(context, _sessionManager, body);

            if(user == null)
            {
                return new Response(ResponseStatusCode.Failed, $"Unknown ssk: {body}");
            }

            var userChatMemberships = await context.ChatMembers
                .Where(cm => cm.AccountId == user.Id)
                .Select(cm => cm.ChatId) 
                .ToListAsync();

            var allUnreadMessages = await context.Messages
                .Where(m => userChatMemberships.Contains(m.ChatId))
                .Include(m => m.Sender) 
                .ToListAsync();

            var serializableMessages = allUnreadMessages.Select(m => new
            {
                Id = m.Id,
                Sender = m.Sender != null ? new PublicAccount(m.Sender.UserName, m.Sender.ProfilePicture, m.Sender.Description, m.Sender.PublicKey) : null!,
                Content = m.Content,
                ChatId = m.ChatId
            }).ToList();

            return new Response(ResponseStatusCode.Ok, JsonSerializer.Serialize(serializableMessages));
        }
        catch(Exception ex)
        {
            Console.WriteLine($"Error in Update: {ex.Message}");
            Console.WriteLine($"Stack Trace: {ex.StackTrace}");
            return new Response(ResponseStatusCode.Failed, "An internal error occurred during update.");
        }
        finally
        {
            context?.Dispose();
        }
    }

    private async Task<Response>LeaveChat(string body)
    {
        Console.WriteLine("Запустил LeaveChat!");

        return new Response(ResponseStatusCode.Ok, _PublicKey);
    }

    private async Task<Response>GetPublicKey()
    {
        return new Response(ResponseStatusCode.Ok, _PublicKey);
    }

    private async Task<PublicAccount>LoadAcc(string id, IPEndPoint iPEndPoint)
    {
        try
        {
            using var udpClient = new UdpClient();
            var LoadData = new Request(" ", RequestMethod.LoadData, id);
            udpClient.Connect(iPEndPoint);
            Console.WriteLine($"Локальный адрес клиента: {((IPEndPoint)udpClient.Client.LocalEndPoint!)}");

            var json = JsonSerializer.Serialize(LoadData);
            var bytes = Encoding.UTF8.GetBytes(json);
            await udpClient.SendAsync(bytes);
            Console.WriteLine("Запрос отправлен");

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
            var result = await udpClient.ReceiveAsync(cts.Token);

            Console.WriteLine($"Ответ от: {result.RemoteEndPoint}");
            var responseStr = Encoding.UTF8.GetString(result.Buffer);
            Console.WriteLine($"Сырой ответ: {responseStr}");

            var response = JsonSerializer.Deserialize<Response>(responseStr);
            Console.WriteLine($"Тело ответа: {response!.Body}");

            var publicUser = JsonSerializer.Deserialize<PublicAccount>(response.Body);        
            
            return publicUser!;
        }

        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return null!; 
        }
    }

    private string _GenerateRandomString(int length = 12)
    {
        const string chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
        StringBuilder result = new StringBuilder(length);
        Random random = new Random();

        for (int i = 0; i < length; i++)
        {
            result.Append(chars[random.Next(chars.Length)]);
        }

        return result.ToString();
    }
}