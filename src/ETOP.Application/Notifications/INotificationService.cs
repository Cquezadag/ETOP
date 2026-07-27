namespace ETOP.Application.Notifications;

public enum NotificationChannelType
{
    Console,
    Webhook,
    Email,
    Slack
}

public interface INotificationService
{
    Task SendNotificationAsync(Notification notification, CancellationToken cancellationToken = default);
    Task SendBatchAsync(IReadOnlyList<Notification> notifications, CancellationToken cancellationToken = default);
}

public class Notification
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid TenantId { get; init; }
    public string Channel { get; init; } = string.Empty;
    public string Recipient { get; init; } = string.Empty;
    public string Subject { get; init; } = string.Empty;
    public string Body { get; init; } = string.Empty;
    public string Severity { get; init; } = "Info";
    public Dictionary<string, string> Metadata { get; init; } = new();
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;
    public DateTime? SentAt { get; set; }
    public bool IsSent { get; set; }
}

public interface INotificationChannel
{
    string ChannelName { get; }
    Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default);
}
