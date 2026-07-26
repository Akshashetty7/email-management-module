using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;

namespace EmailManager.Infrastructure.Mail;

public class ImapEmailReceiver : IEmailReceiver
{
    public MailProtocol Protocol => MailProtocol.Imap;

    public async Task<IReadOnlyList<IncomingEmailDto>> FetchMessagesAsync(
        MailAccount account,
        int maxCount,
        CancellationToken cancellationToken)
    {
        using var client = new ImapClient();

        var secureSocketOptions = account.ReceiveUseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.None;

        await client.ConnectAsync(account.ReceiveHost, account.ReceivePort, secureSocketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(account.Username))
        {
            await client.AuthenticateAsync(account.Username, account.Password, cancellationToken);
        }

        await client.Inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

        var uids = await client.Inbox.SearchAsync(SearchQuery.All, cancellationToken);
        var recentUids = uids.OrderByDescending(u => u.Id).Take(maxCount);

        var results = new List<IncomingEmailDto>();
        foreach (var uid in recentUids)
        {
            var message = await client.Inbox.GetMessageAsync(uid, cancellationToken);
            results.Add(new IncomingEmailDto(
                MessageId: message.MessageId ?? uid.ToString(),
                FromAddress: message.From.Mailboxes.FirstOrDefault()?.Address ?? "unknown",
                Subject: message.Subject ?? string.Empty,
                BodyPreview: (message.TextBody ?? string.Empty).Trim(),
                ReceivedAtUtc: message.Date.UtcDateTime));
        }

        await client.DisconnectAsync(true, cancellationToken);
        return results;
    }
}
