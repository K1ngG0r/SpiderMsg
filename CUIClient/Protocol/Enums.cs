namespace SpiderMSG.Protocol;

public enum RequestMethod
{
    Login,
    Logout,
    LoadData,
    GetPublicKey,
    AcceptLoadRequest,
    ChangeSettings
}

public enum RequestVsMethod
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
    Failed = 1,
    Unauthorized = 2,
    NotFound = 3
}

public enum AcceptType
{
    Open,
    Close
}