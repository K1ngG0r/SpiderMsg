using System.Security.Cryptography.X509Certificates;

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
    Login,
    Logout,
    LoadData,
    GetPublicKey,
    AcceptLoadRequest,
    ChangeSettings
}
public enum ResponseStatusCode
{
    Ok = 0,
    Failed = 1
}