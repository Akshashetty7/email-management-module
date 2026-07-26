using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;
using EmailManager.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace EmailManager.Infrastructure.Sync;

public class MailSyncService
{
    private readonly EmailManagerDbContext _db;
    private readonly IReadOnlyDictionary<MailProtocol, IEmailReceiver> _receiversByProtocol;

    public MailSyncService(EmailManagerDbContext db, IEnumerable<IEmailReceiver> receivers)
    {
        _db = db;
        _receiversByProtocol = receivers.ToDictionary(r => r.Protocol);
    }

    public async Task<int> SyncAccountAsync(int mailAccountId, CancellationToken cancellationToken)
    {
        var account = await _db.MailAccounts.FirstOrDefaultAsync(a => a.Id == mailAccountId, cancellationToken);
        if (account is null || !account.IsActive)
        {
            return 0;
        }

        if (!_receiversByProtocol.TryGetValue(account.ReceiveProtocol, out var receiver))
        {
            throw new InvalidOperationException($"No receiver registered for protocol '{account.ReceiveProtocol}'.");
        }

        var fetchedMessages = await receiver.FetchMessagesAsync(account, maxCount: 25, cancellationToken);

        var existingMessageIds = await _db.Messages
            .Where(m => m.MailAccountId == mailAccountId)
            .Select(m => m.MessageId)
            .ToListAsync(cancellationToken);

        var existingSet = existingMessageIds.ToHashSet(StringComparer.Ordinal);
        var newMessageCount = 0;

        foreach (var messageDto in fetchedMessages)
        {
            if (existingSet.Contains(messageDto.MessageId))
            {
                continue;
            }

            _db.Messages.Add(new EmailMessage
            {
                MailAccountId = mailAccountId,
                MessageId = messageDto.MessageId,
                FromAddress = messageDto.FromAddress,
                Subject = messageDto.Subject,
                BodyPreview = messageDto.BodyPreview,
                ReceivedAtUtc = messageDto.ReceivedAtUtc,
            });

            newMessageCount++;
        }

        account.LastSyncedAtUtc = DateTime.UtcNow;
        await _db.SaveChangesAsync(cancellationToken);

        return newMessageCount;
    }
}
