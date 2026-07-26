using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EmailManager.Infrastructure.Mail;

public class SmtpEmailSender : IEmailSender
{
    public async Task SendAsync(MailAccount account, OutgoingEmail email, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(account.EmailAddress));
        message.To.Add(MailboxAddress.Parse(email.To));
        message.Subject = email.Subject;
        message.Body = new TextPart("plain") { Text = email.Body };

        using var client = new SmtpClient();

        var secureSocketOptions = account.SmtpUseSsl
            ? SecureSocketOptions.SslOnConnect
            : SecureSocketOptions.None;

        await client.ConnectAsync(account.SmtpHost, account.SmtpPort, secureSocketOptions, cancellationToken);

        if (!string.IsNullOrEmpty(account.Username))
        {
            await client.AuthenticateAsync(account.Username, account.Password, cancellationToken);
        }

        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }
}
