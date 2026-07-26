namespace EmailManager.Core.Entities;

public class MailAccount
{
    public int Id { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string EmailAddress { get; set; } = string.Empty;

    public MailProtocol ReceiveProtocol { get; set; }
    public string ReceiveHost { get; set; } = string.Empty;
    public int ReceivePort { get; set; }
    public bool ReceiveUseSsl { get; set; }

    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; }
    public bool SmtpUseSsl { get; set; }

    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? LastSyncedAtUtc { get; set; }

    public List<EmailMessage> Messages { get; set; } = new();
}
