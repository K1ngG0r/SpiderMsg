using Microsoft.EntityFrameworkCore;
using Database;
using Server;

namespace Shared;

public class AuthService
{
    public AuthService(){}
    public async Task<Account?> RegisterAsync(ApplicationDbContext context, PublicAccount acc)
    {
        if (await context.Accounts.AnyAsync(a => a.UserName == acc.UserName))
            return null;

        var account = new Account 
        {
            UserName = acc.UserName,
            ProfilePicture = acc.ProfilePicture,
            Description = acc.Description,
            PublicKey = acc.PublicKey,
                     
        };
        
        context.Accounts.Add(account);
        await context.SaveChangesAsync();
        
        
        return account;
    }

    public async Task<string?> LoginAsync(ApplicationDbContext context, SessionManager sessionManager, PublicAccount acc)
    {
        var account = await context.Accounts.FirstOrDefaultAsync(a => a.UserName == acc.UserName);
        if (account == null)
        {
            Console.WriteLine("He нашёл пользователя");
            await RegisterAsync(context, acc);
            Console.WriteLine("Создал пользователя");
            return await LoginAsync(context, sessionManager, acc); 
        }
            
        string sessionKey = await sessionManager.CreateSession(account, context);
        
        return sessionKey;
    }

    public async Task<Account?> GetAccountBySessionKey(ApplicationDbContext context, SessionManager sessionManager, string sessionKey)
    {
        return Task.Run(() =>sessionManager.GetAccountByKeyAsync(sessionKey, context)).Result;
    }
    
    public void Logout(ApplicationDbContext context, SessionManager sessionManager, string sessionKey)
    {
        Task.Run(() => sessionManager.RemoveSessionAsync(sessionKey, context));
    }
}