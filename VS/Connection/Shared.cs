namespace Shared;

public sealed record Request(
    string publicKey,
    RequestMethod Method,
    string Body);

public sealed record Response(
    ResponseStatusCode Code,
    string Body);

public enum RequestMethod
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
public enum ResponseStatusCode
{
    Ok = 0,
    Failed = 1
}