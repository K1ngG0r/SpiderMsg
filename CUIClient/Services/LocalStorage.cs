using System.Text;
using Microsoft.EntityFrameworkCore;
using SpiderMSG.Models;

namespace SpiderMSG.Services;

public class LocalDbContext : DbContext
{
    public DbSet<Chat> Chats { get; set; } = null!;
    public DbSet<Message> Messages { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SpiderMSG",
            "local.db"
        );
        
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        options.UseSqlite($"Data Source={dbPath}");
    }
}

public class LocalStorage : IDisposable
{
    private readonly string _dbPath;

    public LocalStorage()
    {
        _dbPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "SpiderMSG",
            "local.db"
        );
        
        Directory.CreateDirectory(Path.GetDirectoryName(_dbPath)!);
        EnsureDatabase();
    }

    private void EnsureDatabase()
    {
        try
        {
            using var db = new LocalDbContext();
            db.Database.EnsureCreated();
        }
        catch (Exception ex)
        {
            // Если ошибка - удаляем и создаём заново
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
            using var db = new LocalDbContext();
            db.Database.EnsureCreated();
        }
    }

    // ✅ НОВЫЙ КОНТЕКСТ ДЛЯ КАЖДОЙ ОПЕРАЦИИ (нет конфликта tracking)
    private LocalDbContext CreateContext() => new();

    public async Task<Chat?> GetChatAsync(string chatId)
    {
        await using var db = CreateContext();
        return await db.Chats
            .AsNoTracking()  // ✅ Не отслеживать
            .FirstOrDefaultAsync(c => c.Id == chatId);
    }

    public async Task<List<Chat>> GetAllChatsAsync()
    {
        await using var db = CreateContext();
        return await db.Chats
            .AsNoTracking()  // ✅ Не отслеживать
            .OrderByDescending(c => c.LastActivity)
            .ToListAsync();
    }

    public async Task<List<Chat>> SearchChatsAsync(string query)
    {
        await using var db = CreateContext();
        
        if (string.IsNullOrWhiteSpace(query))
            return await GetAllChatsAsync();
        
        return await db.Chats
            .AsNoTracking()  // ✅ Не отслеживать
            .Where(c => c.Name.Contains(query))
            .OrderByDescending(c => c.LastActivity)
            .ToListAsync();
    }

    public async Task<Chat> SaveChatAsync(string chatId, string name, string? connectionString)
    {
        await using var db = CreateContext();
        
        var chat = await db.Chats.FindAsync(chatId);
        
        if (chat == null)
        {
            chat = new Chat 
            { 
                Id = chatId, 
                Name = name, 
                ConnectionString = connectionString,
                CreatedAt = DateTime.Now,
                LastActivity = DateTime.Now
            };
            db.Chats.Add(chat);
        }
        else
        {
            chat.Name = name;
            if (!string.IsNullOrEmpty(connectionString))
                chat.ConnectionString = connectionString;
            chat.LastActivity = DateTime.Now;
            db.Chats.Update(chat);
        }
        
        await db.SaveChangesAsync();
        return chat;
    }

    public async Task UpdateParticipantsAsync(string chatId, List<string> participants)
    {
        await using var db = CreateContext();
        
        var chat = await db.Chats.FindAsync(chatId);
        if (chat != null)
        {
            chat.Participants = participants;
            await db.SaveChangesAsync();
        }
    }

    public async Task DeleteChatAsync(string chatId)
    {
        await using var db = CreateContext();
        
        var chat = await db.Chats.FindAsync(chatId);
        if (chat != null)
        {
            db.Chats.Remove(chat);
            await db.SaveChangesAsync();
        }
    }

    public async Task<Message> SaveMessageAsync(string chatId, string senderId, string senderName, string content, bool isSentByMe)
    {
        await using var db = CreateContext();
        
        // ✅ НОВЫЙ контекст = нет конфликта tracking
        var message = new Message
        {
            Id = Guid.NewGuid().ToString(),  // ✅ Новый GUID каждый раз
            ChatId = chatId,
            SenderId = senderId,
            SenderName = senderName,
            Content = Encoding.UTF8.GetBytes(content),
            Timestamp = DateTime.Now,
            IsSentByMe = isSentByMe
        };
        
        db.Messages.Add(message);
        
        // Обновляем last activity чата
        var chat = await db.Chats.FindAsync(chatId);
        if (chat != null)
        {
            chat.LastActivity = DateTime.Now;
            db.Chats.Update(chat);
        }
        
        await db.SaveChangesAsync();
        return message;
    }

    public async Task<List<Message>> GetMessagesAsync(string chatId)
    {
        await using var db = CreateContext();
        
        return await db.Messages
            .AsNoTracking()  // ✅ Не отслеживать
            .Where(m => m.ChatId == chatId)
            .OrderBy(m => m.Timestamp)
            .ToListAsync();
    }

    public async Task ClearAllAsync()
    {
        await using var db = CreateContext();
        
        db.Messages.RemoveRange(db.Messages);
        db.Chats.RemoveRange(db.Chats);
        await db.SaveChangesAsync();
    }

    public void Dispose() { }
}