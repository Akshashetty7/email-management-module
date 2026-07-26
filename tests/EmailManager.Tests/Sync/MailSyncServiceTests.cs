using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Infrastructure.Data;
using EmailManager.Infrastructure.Sync;
using EmailManager.Tests.Fakes;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace EmailManager.Tests.Sync;

public class MailSyncServiceTests
{
    private static EmailManagerDbContext CreateInMemoryDb(string dbName)
    {
        var options = new DbContextOptionsBuilder<EmailManagerDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        return new EmailManagerDbContext(options);
    }

    [Fact]
    public async Task SyncAccountAsync_AddsNewMessages_WhenAccountHasNoExistingMessages()
    {
        await using var db = CreateInMemoryDb(nameof(SyncAccountAsync_AddsNewMessages_WhenAccountHasNoExistingMessages));

        var account = new MailAccount { ReceiveProtocol = MailProtocol.Imap, IsActive = true };
        db.MailAccounts.Add(account);
        await db.SaveChangesAsync();

        var fetched = new List<IncomingEmailDto>
        {
            new("msg-1", "a@example.test", "Subject 1", "Body 1", DateTime.UtcNow),
            new("msg-2", "b@example.test", "Subject 2", "Body 2", DateTime.UtcNow),
        };
        var receiver = new FakeEmailReceiver(MailProtocol.Imap, fetched);
        var syncService = new MailSyncService(db, new[] { receiver });

        var newCount = await syncService.SyncAccountAsync(account.Id, CancellationToken.None);

        Assert.Equal(2, newCount);
        Assert.Equal(2, await db.Messages.CountAsync());
    }

    [Fact]
    public async Task SyncAccountAsync_SkipsDuplicates_WhenMessageAlreadyExists()
    {
        await using var db = CreateInMemoryDb(nameof(SyncAccountAsync_SkipsDuplicates_WhenMessageAlreadyExists));

        var account = new MailAccount { ReceiveProtocol = MailProtocol.Imap, IsActive = true };
        db.MailAccounts.Add(account);
        db.Messages.Add(new EmailMessage
        {
            MailAccount = account,
            MessageId = "msg-1",
            FromAddress = "a@example.test",
            Subject = "Existing",
            ReceivedAtUtc = DateTime.UtcNow,
        });
        await db.SaveChangesAsync();

        var fetched = new List<IncomingEmailDto>
        {
            new("msg-1", "a@example.test", "Subject 1 (refetched)", "Body 1", DateTime.UtcNow),
            new("msg-2", "b@example.test", "Subject 2", "Body 2", DateTime.UtcNow),
        };
        var receiver = new FakeEmailReceiver(MailProtocol.Imap, fetched);
        var syncService = new MailSyncService(db, new[] { receiver });

        var newCount = await syncService.SyncAccountAsync(account.Id, CancellationToken.None);

        Assert.Equal(1, newCount);
        Assert.Equal(2, await db.Messages.CountAsync());
    }

    [Fact]
    public async Task SyncAccountAsync_DoesNotCallReceiver_WhenAccountIsInactive()
    {
        await using var db = CreateInMemoryDb(nameof(SyncAccountAsync_DoesNotCallReceiver_WhenAccountIsInactive));

        var account = new MailAccount { ReceiveProtocol = MailProtocol.Imap, IsActive = false };
        db.MailAccounts.Add(account);
        await db.SaveChangesAsync();

        var receiver = new FakeEmailReceiver(MailProtocol.Imap, new List<IncomingEmailDto>());
        var syncService = new MailSyncService(db, new[] { receiver });

        var newCount = await syncService.SyncAccountAsync(account.Id, CancellationToken.None);

        Assert.Equal(0, newCount);
        Assert.Equal(0, receiver.FetchCallCount);
    }

    [Fact]
    public async Task SyncAccountAsync_Throws_WhenNoReceiverRegisteredForProtocol()
    {
        await using var db = CreateInMemoryDb(nameof(SyncAccountAsync_Throws_WhenNoReceiverRegisteredForProtocol));

        var account = new MailAccount { ReceiveProtocol = MailProtocol.Pop3, IsActive = true };
        db.MailAccounts.Add(account);
        await db.SaveChangesAsync();

        var receiver = new FakeEmailReceiver(MailProtocol.Imap, new List<IncomingEmailDto>());
        var syncService = new MailSyncService(db, new[] { receiver });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => syncService.SyncAccountAsync(account.Id, CancellationToken.None));
    }
}
