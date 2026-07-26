using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;
using MailKit.Net.Pop3;
using MailKit.Security;

namespace EmailManager.Infrastructure.Mail;

public class Pop3EmailReceiver : IEmailReceiver
{
    public MailProtocol Protocol => MailProtocol.Pop3;

    public async Task<IReadOnlyList<IncomingEmailDto>> FetchMessagesAsync(
        MailAccount account,
        int maxCount,
        CancellationToken cancellationToken)
    {
        using var client = new Pop3Client();

        var secureSocketOptions = account.ReceiveUseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.None;

        await client.ConnectAsync(account.ReceiveHost, account.ReceivePort, secureSocketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(account.Username))
        {
            await client.AuthenticateAsync(account.Username, account.Password, cancellationToken);
        }

        var messageCount = await client.GetMessageCountAsync(cancellationToken);
        var startIndex = Math.Max(0, messageCount - maxCount);

        var results = new List<IncomingEmailDto>();
        for (var index = startIndex; index < messageCount; index++)
        {
            var message = await client.GetMessageAsync(index, cancellationToken);
            var uid = client.GetMessageUid(index);

            results.Add(new IncomingEmailDto(
                MessageId: string.IsNullOrEmpty(message.MessageId) ? uid : message.MessageId,
                FromAddress: message.From.Mailboxes.FirstOrDefault()?.Address ?? "unknown",
                Subject: message.Subject ?? string.Empty,
                BodyPreview: (message.TextBody ?? string.Empty).Trim(),
                ReceivedAtUtc: message.Date.UtcDateTime));
        }

        await client.DisconnectAsync(true, cancellationToken);
        return results;
    }
}
