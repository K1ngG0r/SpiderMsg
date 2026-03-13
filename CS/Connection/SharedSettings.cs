using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Server;

//Login
public sealed record LoginRequest(
    string Username,
    string Password
);
//response - string sessionkey


//Register
public sealed record RegisterRequest(
    string Username,
    string Password
);
//response - string sessionkey


//LoadUser
//Request - userId
//Response - publicAccount
public sealed record PublicAccount(
    string UserName,
    byte[] ProfilePicture,
    string Description,
    string PublicKey, 

    string serverIp,
    int serverPort
);


//Logout
//Request - SessionKey
//Response - Empty


//GetPublicKey
//Request - Empty
//Response - PublicKey


//AcceptLoadRequest
//Request - AcceptLoadRequest

public sealed record AcceptLoadRequest(
    string SessionKey,
    AcceptType Type
);
public enum AcceptType
{
    Open,
    Close
}

//Response - id


//ChangeSettings
//Request - ChangeSettingsRequest
public sealed record ChangeSettingsRequest(
    string SessionKey,
    PublicAccount NewAccount
);
//Response - Id