using System.Net;

namespace Shared;

//Register
//Request - RegisterRequest
public sealed record VSRegisterRequest(
    string ServerIp,
    int ServerPort,
    string AccountId
);
//Response - SesionKey 

//CreateChat
//Request - ChatSettings 
public sealed record CreateChatRequest(
    string SessionKey,
    ChatSettings Settings
);

// Response - CreateChatResponse
public sealed record CreateChatResponse(
    string ChatId,
    string ConnectionString
);


//ConnectChat
//Request - ConnectChatSettings
public sealed record ConnectChatSettings(
    string SessionKey,
    string Connectionstring
);
//Response - ChatId


//SendMsg
//Request - SendMsgSettings
public sealed record SendMsgSettings(
    string SessionKey,
    string ChatId,
    byte[] Message
);
//Response - Empty

//Update 
//Requst - SesionKey
//Response - List<Update>
 

//LeaveChat
//Request - SessionKey
//Response - Empty


//GetPublicKey
//Request - Empty
//Response - PublicKey

