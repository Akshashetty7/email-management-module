using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;

namespace EmailManager.Core.Interfaces;

public interface IEmailSender
{
    Task SendAsync(MailAccount account, OutgoingEmail email, CancellationToken cancellationToken);
}
