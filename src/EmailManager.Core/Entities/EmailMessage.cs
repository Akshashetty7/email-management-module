namespace EmailManager.Core.Entities;

public class EmailMessage
{
    public int Id { get; set; }
    public int MailAccountId { get; set; }
    public MailAccount? MailAccount { get; set; }

    public string MessageId { get; set; } = string.Empty;
    public string FromAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyPreview { get; set; } = string.Empty;
    public DateTime ReceivedAtUtc { get; set; }
    public DateTime FetchedAtUtc { get; set; } = DateTime.UtcNow;
}
