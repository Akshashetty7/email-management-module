namespace EmailManager.Core.Dtos;

public record OutgoingEmail(string To, string Subject, string Body);

public record IncomingEmailDto(
    string MessageId,
    string FromAddress,
    string Subject,
    string BodyPreview,
    DateTime ReceivedAtUtc);
