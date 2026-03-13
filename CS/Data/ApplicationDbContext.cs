using Microsoft.EntityFrameworkCore;
using Shared;

namespace Database;
public class ApplicationDbContext : DbContext
{
    public DbSet<Account> Accounts { get; set; } = null!;
    public DbSet<Session> Sessions {get; set; } = null!;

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

            entity.Property(u => u.PasswordHash)
                .IsRequired()
                .HasMaxLength(256);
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

    }
}