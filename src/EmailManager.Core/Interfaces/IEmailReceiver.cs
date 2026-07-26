using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;

namespace EmailManager.Core.Interfaces;

public interface IEmailReceiver
{
    MailProtocol Protocol { get; }

    Task<IReadOnlyList<IncomingEmailDto>> FetchMessagesAsync(
        MailAccount account,
        int maxCount,
        CancellationToken cancellationToken);
}
