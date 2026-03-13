namespace SpiderMSG.Protocol;

public sealed record Response(
    ResponseStatusCode Code,
    string Body
);