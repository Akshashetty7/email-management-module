using EmailManager.Core.Entities;

namespace EmailManager.Api.Contracts;

public record CreateMailAccountRequest(
    string DisplayName,
    string EmailAddress,
    MailProtocol ReceiveProtocol,
    string ReceiveHost,
    int ReceivePort,
    bool ReceiveUseSsl,
    string SmtpHost,
    int SmtpPort,
    bool SmtpUseSsl,
    string Username,
    string Password);

public record MailAccountResponse(
    int Id,
    string DisplayName,
    string EmailAddress,
    MailProtocol ReceiveProtocol,
    bool IsActive,
    DateTime? LastSyncedAtUtc);

public record SendEmailRequest(string To, string Subject, string Body);

public record EmailMessageResponse(
    int Id,
    string MessageId,
    string FromAddress,
    string Subject,
    string BodyPreview,
    DateTime ReceivedAtUtc);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
