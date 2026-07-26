using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;

namespace EmailManager.Tests.Fakes;

public class FakeEmailReceiver : IEmailReceiver
{
    private readonly List<IncomingEmailDto> _messagesToReturn;

    public MailProtocol Protocol { get; }
    public int FetchCallCount { get; private set; }

    public FakeEmailReceiver(MailProtocol protocol, List<IncomingEmailDto> messagesToReturn)
    {
        Protocol = protocol;
        _messagesToReturn = messagesToReturn;
    }

    public Task<IReadOnlyList<IncomingEmailDto>> FetchMessagesAsync(
        MailAccount account,
        int maxCount,
        CancellationToken cancellationToken)
    {
        FetchCallCount++;
        return Task.FromResult<IReadOnlyList<IncomingEmailDto>>(_messagesToReturn);
    }
}
