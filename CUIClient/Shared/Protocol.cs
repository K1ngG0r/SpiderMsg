using System.Text.Json.Serialization;

namespace Shared;

// ========== CS PROTOCOL ==========

public sealed record LoginRequest(string Username, string Password);
public sealed record RegisterRequest(string Username, string Password);

public sealed record PublicAccount(
    string UserName,
    byte[]? ProfilePicture,
    string Description,
    string PublicKey
);

public sealed record AcceptLoadRequest(string SessionKey, AcceptType Type);
public enum AcceptType { Open, Close }

public sealed record ChangeSettingsRequest(string SessionKey, PublicAccount NewAccount);

// ========== VS PROTOCOL ==========

public sealed record VSRegisterRequest(string ServerIp, int ServerPort, string AccountId);

public sealed record ChatSettings(string Name, string Description, byte[]? Picture);

public sealed record CreateChatRequest(string SessionKey, ChatSettings Settings);
public sealed record CreateChatResponse(string ChatId, string ConnectionString);

public sealed record ConnectChatSettings(string SessionKey, string ConnectionString);

public sealed record SendMsgSettings(string SessionKey, string ChatId, byte[] Message);

// ========== ОБЩИЕ ТИПЫ ==========

public sealed record Update(
    string Type,          // "NewMessage", "UserJoined", "ChatUpdated", etc.
    string Data,          // JSON с данными
    long Timestamp        // Unix time ms
);

// 📦 UDP-конверт (универсальная обёртка)
public sealed record UdpPacket
{
    public Guid Id { get; init; } = Guid.NewGuid();
    
    // Маршрутизация: какой сервер обрабатывает?
    public ServerType Target { get; init; } = ServerType.CS;
    
    // Метод протокола
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public CsMethod? CsMethod { get; init; }
    
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public VsMethod? VsMethod { get; init; }
    
    // Тело запроса (JSON конкретного рекорда)
    public string Body { get; init; } = string.Empty;
    
    // Аутентификация
    public string? SessionKey { get; init; }
    public string PublicKey { get; init; } = string.Empty;
    
    // Мета
    public long Timestamp { get; init; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    public int RetryCount { get; init; } = 0;
}

public enum ServerType { CS, VS }

public enum CsMethod
{
    Login,
    Logout,
    LoadData,
    GetPublicKey,
    AcceptLoadRequest,
    ChangeSettings
}

public enum VsMethod
{
    Register,
    CreateChat,
    LoadData,
    ConnectChat,
    SendMsg,
    Update,
    LeaveChat,
    GetPublicKey
}

public enum ResponseCode { Ok = 0, Failed = 1, Unauthorized = 2, NotFound = 3 }

// 📥 Ответ от сервера
public sealed record UdpResponse
{
    public Guid RequestId { get; init; }
    public ResponseCode Code { get; init; }
    public string Body { get; init; } = string.Empty;  // JSON ответа
    public string? Error { get; init; }
    public long Timestamp { get; init; } = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}