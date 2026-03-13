using Microsoft.EntityFrameworkCore;
using Database;
using Server;

namespace Shared;

public class AuthService
{
    private readonly ApplicationDbContext _db;
    private readonly PasswordManager _passwordManager;
    private readonly SessionManager _sessionManager;

    public AuthService(
        ApplicationDbContext db,
        PasswordManager passwordManager,
        SessionManager sessionManager)
    {
        _db = db;
        _passwordManager = passwordManager;
        _sessionManager = sessionManager;
    }

    public async Task<Account?> RegisterAsync(string username, string password)
    {  
        if (await _db.Accounts.AnyAsync(a => a.UserName == username))
            return null;

        var account = new Account 
        {
            UserName = username,
            PasswordHash = _passwordManager.HashPassword(password)
        };
        
        _db.Accounts.Add(account);
        await _db.SaveChangesAsync();
        
        return account;
    }

    public async Task<string?> LoginAsync(string username, string password)
    {
        var account = await _db.Accounts.FirstOrDefaultAsync(a => a.UserName == username);
        if (account == null)
        {
            Console.WriteLine("He нашёл пользователя");
            await RegisterAsync(username, password);
            Console.WriteLine("Создал пользователя");
            return await LoginAsync(username, password); 
        }
        
        if (!_passwordManager.VerifyPassword(password, account.PasswordHash))
            return null; 
            
        string sessionKey = Task.Run(() => _sessionManager.CreateSession(account, _db)).Result;
        
        return sessionKey;
    }
    
    public async Task<Account?> GetAccountBySessionKey(string sessionKey)
    {
        return Task.Run(() =>_sessionManager.GetAccountByKeyAsync(sessionKey, _db)).Result;
    }
    
    public void Logout(string sessionKey)
    {
        Task.Run(() => _sessionManager.RemoveSessionAsync(sessionKey, _db));
    }
}