using System;

namespace Shared;

public class PasswordManager
{   
    private readonly int _workFactor;

    public PasswordManager(int workFactor = 10)
    {
        _workFactor = workFactor;
    }

    public string HashPassword(string password)
    {
        Console.WriteLine($"[BCrypt] Hashing with work factor {_workFactor}...");
        
        string hash = "";
        try{
            // BCrypt сам генерирует соль и делает всё внутри
            hash = BCrypt.Net.BCrypt.HashPassword(password, _workFactor);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"💥 HashPassword CRASH: {ex.GetType().Name}: {ex.Message}");
            Console.WriteLine(ex.StackTrace);
            throw;
        }

        Console.WriteLine($"[BCrypt] Hash completed");
        return hash;
    }

    public bool VerifyPassword(string password, string? storedHash)
    {
        if (string.IsNullOrEmpty(storedHash))
        {
            // Имитация задержки для защиты от timing-атак
            System.Threading.Thread.Sleep(200); 
            return false;
        }

        try
        {
            return BCrypt.Net.BCrypt.Verify(password, storedHash);
        }
        catch
        {
            return false;
        }
    }
}