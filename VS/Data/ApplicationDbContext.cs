using Microsoft.EntityFrameworkCore;
using Shared;


namespace Database;
public class ApplicationDbContext : DbContext
{
    public DbSet<Account> Accounts { get; set; } = null!;
    public DbSet<Session> Sessions {get; set; } = null!;
    public DbSet<Chat> Chats{get; set; } = null!;
    public DbSet<Message> Messages{get; set;} = null!;

    public DbSet<ChatMember> ChatMembers { get; set; } = null!;
    

    public ApplicationDbContext(){}
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) 
        : base(options){}

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite("Data Source=Data/Database/messenger.db");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(entity =>
        {
            entity.HasKey(u => u.Id);
            
            entity.Property(u => u.Id)
                .HasMaxLength(100);
            
            entity.Property(u => u.UserName)
                .IsRequired()
                .HasMaxLength(100);
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(s => s.Key);
            
            entity.Property(s => s.Key).HasMaxLength(256);
            
            entity.HasOne(s => s.Account)
                .WithMany(a => a.Sessions)
                .HasForeignKey(s => s.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
                
            entity.HasIndex(s => s.AccountId);
        });

        modelBuilder.Entity<ChatMember>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.ChatId, e.AccountId }).IsUnique();

            entity.HasOne(e => e.Chat)
                .WithMany(c => c.Members)
                .HasForeignKey(e => e.ChatId)
                .OnDelete(DeleteBehavior.Cascade); 

            entity.HasOne(e => e.Account)
                .WithMany(a => a.ChatMemberships)
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.ClientCascade); 
        });

        
    }
}