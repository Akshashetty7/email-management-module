using EmailManager.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace EmailManager.Infrastructure.Data;

public class EmailManagerDbContext : DbContext
{
    public EmailManagerDbContext(DbContextOptions<EmailManagerDbContext> options)
        : base(options)
    {
    }

    public DbSet<MailAccount> MailAccounts => Set<MailAccount>();
    public DbSet<EmailMessage> Messages => Set<EmailMessage>();
    public DbSet<SentEmailLog> SentEmailLogs => Set<SentEmailLog>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<MailAccount>(entity =>
        {
            entity.Property(a => a.ReceiveProtocol).HasConversion<string>();
        });

        modelBuilder.Entity<EmailMessage>(entity =>
        {
            entity.HasIndex(m => new { m.MailAccountId, m.MessageId }).IsUnique();
            entity.HasOne(m => m.MailAccount)
                .WithMany(a => a.Messages)
                .HasForeignKey(m => m.MailAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SentEmailLog>(entity =>
        {
            entity.HasOne(s => s.MailAccount)
                .WithMany()
                .HasForeignKey(s => s.MailAccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
