using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;
using Database;
using Microsoft.EntityFrameworkCore;

namespace Shared;

public class ChatMember
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid ChatId { get; set; }
    public Guid AccountId { get; set; }

    public Chat Chat { get; set; } = null!;
    public Account Account { get; set; } = null!;

    public Role Role { get; set; }
}

public class Chat
{
    [Key]
    public Guid Id { get; set; }

    public ICollection<ChatMember> Members { get; set; } = new List<ChatMember>();
    
    public required ChatSettings Settings { get; set; }

    [ForeignKey(nameof(Settings))]
    public Guid SettingsId { get; set; } 
    
    public required string ConnectionString{get; set; }

    public async Task AddUserAsync(ApplicationDbContext context, Account acc, Role role)
    {
        var existingMembership = await context.ChatMembers
            .AnyAsync(cm => cm.ChatId == this.Id && cm.AccountId == acc.Id);

        if (existingMembership)
        {
            throw new InvalidOperationException($"User with Id {acc.Id} already exists in chat {this.Id}.");
        }

        var member = new ChatMember
        {
            ChatId = this.Id,
            AccountId = acc.Id,
            Role = role
        };

        context.ChatMembers.Add(member);

        Members.Add(member);
    }
}


public enum Role
{
    Creator,
    Admin,
    Member
}