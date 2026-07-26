namespace EmailManager.Core.Entities;

public class SentEmailLog
{
    public int Id { get; set; }
    public int MailAccountId { get; set; }
    public MailAccount? MailAccount { get; set; }

    public string ToAddress { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public bool Succeeded { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime SentAtUtc { get; set; } = DateTime.UtcNow;
}
