using System.Text;
using System.Text.Json;
using Shared;
using Database;
using System.Net;

namespace Server;

public class MessageHandler
{
    private string _PublicKey { get; set; }

    private ApplicationDbContext _context = new ApplicationDbContext();

    private PasswordManager _passwordManager;
    private SessionManager _sessionManager;

    private AuthService _authService;

    public MessageHandler()
    {
        _PublicKey = "asa";

        //Определяем менеджеры и сервисы
        _passwordManager = new PasswordManager();
        _sessionManager = new SessionManager();

        _authService = new AuthService(_context, _passwordManager, _sessionManager);
        
        // Создаем БД если не существует
        _context.Database.EnsureCreated();
        
        // Загружаем пользователей ИЗ БДl
        var _users = _context.Accounts.ToDictionary(x => x.Id!, x => x);
        
        Console.WriteLine($"Загружено {_users.Count} пользователей из БД");
        try
        {
            foreach(var acc in _context.Accounts)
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
            RequestMethod.Login => Task.Run(() => Login(request.Body)).Result,
            RequestMethod.Logout => Task.Run(() => Logout(request.Body)).Result,
            RequestMethod.AcceptLoadRequest => Task.Run(() => AcceptLoadRequestAsync(request.Body)).Result,
            RequestMethod.LoadData => Task.Run(() => LoadUser(request.Body)).Result,
            RequestMethod.GetPublicKey => Task.Run(() => GetPublicKey()).Result,
            RequestMethod.ChangeSettings => Task.Run(() => ChangeSettings(request.Body)).Result,
            _ => new Response( ResponseStatusCode.Failed, "Команда не распознана")
        };

        return response;
    }
    private Response Login(string stringMessage)
    {
        Console.WriteLine("Login запущен!");
        try
        {
            var settings = JsonSerializer.Deserialize<LoginRequest>(stringMessage);

            var result = Task.Run(() =>_authService.LoginAsync(settings!.Username, settings.Password)).Result;   

            Console.WriteLine(Task.Run(() =>_sessionManager.GetAccountByKeyAsync(result!, _context)).Result!.UserName);

            return new Response(ResponseStatusCode.Ok, result!);
        }
        catch(Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
            return new Response(ResponseStatusCode.Failed, ex.Message);
        }
    }
    
    private async Task<Response>Logout(string body)
    {
        Console.WriteLine("Logout запущен!");
        try{
            var account = Task.Run(() =>_authService.GetAccountBySessionKey(body)).Result;

            if(account == null)
            {
                Console.WriteLine("Не нашёл пользователя");
                return new Response(ResponseStatusCode.Failed, "Unknown SSK");
            }
            Console.WriteLine("Нашёл пользователя");

            _authService.Logout(body);
            Console.WriteLine($"Заккрыл сессию {body} для {account.UserName}");

            return new Response(ResponseStatusCode.Ok, account.Id.ToString());
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return new Response(ResponseStatusCode.Failed, ex.Message);
        }
    }

    private async Task<Response> AcceptLoadRequestAsync(string body)
    {
        Console.WriteLine("AcceptLoadRequestAsync запущен!");
        try{
            var loadRequest = JsonSerializer.Deserialize<AcceptLoadRequest>(body);

            Console.WriteLine(loadRequest!.SessionKey);

            var account = Task.Run(() =>_authService.GetAccountBySessionKey(loadRequest!.SessionKey)).Result;

            if(account == null)
            {
                Console.WriteLine("Не нашёл пользователя");
                return new Response(ResponseStatusCode.Failed, "Unknown SSK");
            }
            Console.WriteLine("Нашёл пользователя");

            switch(loadRequest!.Type)
            {
                case AcceptType.Open:
                    account.isAcceptLoad = true;
                    Console.WriteLine($"Открыл окно для {account.UserName}");
                    break;
                case AcceptType.Close:
                    account.isAcceptLoad = false;
                    Console.WriteLine($"Закрыл окно для {account.UserName}");
                    break;
                default:
                    break;
            }

            return new Response(ResponseStatusCode.Ok, account.Id.ToString());
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return new Response(ResponseStatusCode.Failed, ex.Message);
        }
    }
    
    private async Task<Response> LoadUser(string body)
    {
        Console.WriteLine("LoadUser запущен!");
        try
        {
            var tampleUser = _context.Accounts.FirstOrDefault(x => x.Id == Guid.Parse(body));

            if(tampleUser == null || !tampleUser.isAcceptLoad)
                return new Response(ResponseStatusCode.Failed, "Unknown user!");

            var publicUser = new PublicAccount(
                tampleUser.UserName,
                tampleUser.ProfilePicture,
                tampleUser.Description,
                tampleUser.PublicKey, 
                "127.0.0.1",
                7000
            );

            string stringPublicUser = JsonSerializer.Serialize(publicUser);

            return new Response(ResponseStatusCode.Ok, stringPublicUser);
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);

            return new Response(ResponseStatusCode.Failed, ex.Message);
        }
    }

    private async Task<Response>GetPublicKey()
    {
        Console.WriteLine("GetPublicKey  запущен!");
        return new Response(ResponseStatusCode.Ok, _PublicKey);
    }

    private async Task<Response> ChangeSettings(string body)
    {
        Console.WriteLine("ChangeSettings запущен!");

        try{
            var changeRequest = JsonSerializer.Deserialize<ChangeSettingsRequest>(body);

            var account = Task.Run(() =>_authService.GetAccountBySessionKey(changeRequest!.SessionKey)).Result;

            if(account == null)
            {
                Console.WriteLine("Не нашёл пользователя");
                return new Response(ResponseStatusCode.Failed, "Unknown SSK");
            }
            Console.WriteLine("Нашёл пользователя");

            var newAcc = changeRequest!.NewAccount;

            account.UserName = newAcc.UserName;
            account.ProfilePicture = newAcc.ProfilePicture;
            account.Description = newAcc.Description;
            account.PublicKey = newAcc.PublicKey;

            _context.SaveChanges();

            return new Response(ResponseStatusCode.Ok, account.Id.ToString());
        }
        catch(Exception ex)
        {
            Console.WriteLine(ex.Message);
            return new Response(ResponseStatusCode.Failed, ex.Message);
        }
    }
}