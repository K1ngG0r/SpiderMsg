namespace SpiderMSG.Protocol;

// ─── Базовые запросы ─────────────────────────────────────────
public sealed record Request(
    string publicKey,
    RequestMethod Method,
    string Body
);

public sealed record RequestVs(
    string publicKey,
    RequestVsMethod Method,
    string Body
);

// ─── CS Запросы (авторизация, профиль) ───────────────────────
public sealed record LoginRequest(string Username, string Password);
public sealed record RegisterRequest(string Username, string Password);

public sealed record PublicAccount(
    string UserName,
    byte[]? ProfilePicture,
    string Description,
    string PublicKey
);

public sealed record AcceptLoadRequest(string SessionKey, AcceptType Type);
public sealed record ChangeSettingsRequest(string SessionKey, PublicAccount NewAccount);

// ─── VS Запросы (чаты, сообщения) ────────────────────────────
public sealed record VSRegisterRequest(string ServerIp, int ServerPort, string AccountId);

public sealed record ChatSettings(string Name, string Description, byte[]? Picture);

public sealed record CreateChatRequest(string SessionKey, ChatSettings Settings);
public sealed record CreateChatResponse(string ChatId, string ConnectionString);

public sealed record ConnectChatSettings(string SessionKey, string ConnectionString);

public sealed record SendMsgSettings(string SessionKey, string ChatId, byte[] Message);

// ─── Обновления ──────────────────────────────────────────────
public sealed record Update(
    string Type,
    byte[] Data,
    long Timestamp
);