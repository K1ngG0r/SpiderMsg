using Database;
using Microsoft.EntityFrameworkCore;
using Server;
using System.Security.Cryptography;

namespace Shared;

public class SessionManager
{
    // Убираем Dictionary и lock, так как храним всё в БД
    // private readonly Dictionary<string, Account> _sessions = new(); 

    public async Task<string> CreateSession(Account account, ApplicationDbContext db)
    {
        var key = GenerateKey();
        
        var session = new Session
        {
            Key = key,
            AccountId = account.Id
        };

        db.Sessions.Add(session);
        await db.SaveChangesAsync();
        
        return key;
    }
    
    public async Task<Account?> GetAccountByKeyAsync(string key, ApplicationDbContext db)
    {
        if (string.IsNullOrEmpty(key)) return null;
        
        // Ищем сессию в БД и подгружаем данные аккаунта
        var session = await db.Sessions
            .Include(s => s.Account)
            .FirstOrDefaultAsync(s => s.Key == key);
            
        return session?.Account;
    }
    
    public async Task<bool> RemoveSessionAsync(string key, ApplicationDbContext db)
    {
        var session = await db.Sessions.FirstOrDefaultAsync(s => s.Key == key);
        if (session != null)
        {
            db.Sessions.Remove(session);
            await db.SaveChangesAsync();
            return true;
        }
        return false;
    }

    private static string GenerateKey(int length = 32)
    {
        byte[] randomBytes = new byte[length];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }
}