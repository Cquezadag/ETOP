using System.Collections.Concurrent;
using System.Net;
using System.Net.Mail;
using System.Text.Json;
using ETOP.Application.NotificationPreferences;
using ETOP.Application.Notifications;
using Microsoft.Extensions.Logging;

namespace ETOP.Infrastructure.Services.Telemetry;

public class NotificationService : INotificationService
{
    private readonly ConcurrentDictionary<string, INotificationChannel> _channels = new();
    private readonly INotificationPreferenceService _preferenceService;
    private readonly ILogger<NotificationService> _logger;

    public NotificationService(INotificationPreferenceService preferenceService, ILogger<NotificationService> logger)
    {
        _preferenceService = preferenceService;
        _logger = logger;
    }

    public void RegisterChannel(INotificationChannel channel)
    {
        _channels.AddOrUpdate(channel.ChannelName, channel, (_, _) => channel);
        _logger.LogInformation("Registered notification channel: {Channel}", channel.ChannelName);
    }

    public async Task SendNotificationAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        var preferences = await _preferenceService.GetPreferencesForRuleAsync(
            notification.TenantId, notification.Metadata.GetValueOrDefault("ruleId") ?? string.Empty, cancellationToken);

        if (preferences.Count == 0)
        {
            _logger.LogDebug("No notification preferences for tenant {TenantId}, using default channel {Channel}",
                notification.TenantId, notification.Channel);

            if (_channels.TryGetValue(notification.Channel, out var defaultChannel))
            {
                var success = await defaultChannel.SendAsync(notification, cancellationToken);
                notification.IsSent = success;
                notification.SentAt = success ? DateTime.UtcNow : null;
            }
            return;
        }

        foreach (var pref in preferences)
        {
            if (_channels.TryGetValue(pref.Channel, out var channel))
            {
                var notificationForChannel = new Notification
                {
                    Id = notification.Id,
                    TenantId = notification.TenantId,
                    Channel = pref.Channel,
                    Recipient = pref.Recipient,
                    Subject = notification.Subject,
                    Body = notification.Body,
                    Severity = notification.Severity,
                    Metadata = notification.Metadata,
                    CreatedAt = notification.CreatedAt
                };

                var success = await channel.SendAsync(notificationForChannel, cancellationToken);
                notification.IsSent = notification.IsSent || success;

                _logger.LogInformation("Notification {NotificationId} sent via {Channel} to {Recipient}: {Success}",
                    notification.Id, pref.Channel, pref.Recipient, success);
            }
            else
            {
                _logger.LogWarning("Notification channel {Channel} not registered", pref.Channel);
            }
        }

        if (notification.IsSent)
            notification.SentAt = DateTime.UtcNow;
    }

    public async Task SendBatchAsync(IReadOnlyList<Notification> notifications, CancellationToken cancellationToken = default)
    {
        foreach (var notification in notifications)
        {
            await SendNotificationAsync(notification, cancellationToken);
        }
    }
}

public class ConsoleNotificationChannel : INotificationChannel
{
    public string ChannelName => "Console";

    public Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        Console.WriteLine($"[{notification.Severity}] {notification.Subject}: {notification.Body}");
        return Task.FromResult(true);
    }
}

public class WebhookNotificationChannel : INotificationChannel
{
    private readonly HttpClient _httpClient;
    private readonly string _webhookUrl;
    private readonly ILogger<WebhookNotificationChannel> _logger;

    public string ChannelName => "Webhook";

    public WebhookNotificationChannel(HttpClient httpClient, string webhookUrl, ILogger<WebhookNotificationChannel> logger)
    {
        _httpClient = httpClient;
        _webhookUrl = webhookUrl;
        _logger = logger;
    }

    public async Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            var payload = JsonSerializer.Serialize(new
            {
                notification.Id,
                notification.Subject,
                notification.Body,
                notification.Severity,
                notification.CreatedAt
            });

            var content = new StringContent(payload, System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(_webhookUrl, content, cancellationToken);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send webhook notification {NotificationId}", notification.Id);
            return false;
        }
    }
}

public class EmailNotificationChannel : INotificationChannel
{
    private readonly SmtpClient _smtpClient;
    private readonly string _fromAddress;
    private readonly ILogger<EmailNotificationChannel> _logger;

    public string ChannelName => "Email";

    public EmailNotificationChannel(SmtpClient smtpClient, string fromAddress, ILogger<EmailNotificationChannel> logger)
    {
        _smtpClient = smtpClient;
        _fromAddress = fromAddress;
        _logger = logger;
    }

    public async Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            var severityColor = notification.Severity switch
            {
                "Critical" => "#dc3545",
                "High" => "#fd7e14",
                "Medium" => "#ffc107",
                "Low" => "#28a745",
                _ => "#6c757d"
            };

            var htmlBody = $"""
                <html>
                <body style="font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;">
                    <div style="background-color: {severityColor}; color: white; padding: 12px 16px; border-radius: 4px 4px 0 0;">
                        <strong style="font-size: 14px;">[{notification.Severity}] {notification.Subject}</strong>
                    </div>
                    <div style="border: 1px solid #ddd; border-top: none; padding: 16px; border-radius: 0 0 4px 4px;">
                        <p style="color: #333; line-height: 1.5;">{notification.Body}</p>
                        <hr style="border: none; border-top: 1px solid #eee; margin: 12px 0;">
                        <p style="color: #999; font-size: 12px;">
                            ETOP Alert &bull; {notification.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC
                        </p>
                    </div>
                </body>
                </html>
                """;

            using var message = new MailMessage(_fromAddress, notification.Recipient)
            {
                Subject = $"[ETOP {notification.Severity}] {notification.Subject}",
                Body = htmlBody,
                IsBodyHtml = true
            };

            await _smtpClient.SendMailAsync(message, cancellationToken);
            _logger.LogInformation("Email notification {NotificationId} sent to {Recipient}", notification.Id, notification.Recipient);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email notification {NotificationId} to {Recipient}", notification.Id, notification.Recipient);
            return false;
        }
    }
}

public class SlackNotificationChannel : INotificationChannel
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<SlackNotificationChannel> _logger;

    public string ChannelName => "Slack";

    public SlackNotificationChannel(HttpClient httpClient, ILogger<SlackNotificationChannel> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<bool> SendAsync(Notification notification, CancellationToken cancellationToken = default)
    {
        try
        {
            var color = notification.Severity switch
            {
                "Critical" => "#dc3545",
                "High" => "#fd7e14",
                "Medium" => "#ffc107",
                "Low" => "#28a745",
                _ => "#6c757d"
            };

            var payload = new
            {
                attachments = new[]
                {
                    new
                    {
                        color,
                        blocks = new object[]
                        {
                            new
                            {
                                type = "header",
                                text = new
                                {
                                    type = "plain_text",
                                    text = $"[{notification.Severity}] {notification.Subject}",
                                    emoji = true
                                }
                            },
                            new
                            {
                                type = "section",
                                text = new
                                {
                                    type = "mrkdwn",
                                    text = notification.Body
                                }
                            },
                            new
                            {
                                type = "context",
                                elements = new object[]
                                {
                                    new
                                    {
                                        type = "mrkdwn",
                                        text = $"_ETOP Alert • {notification.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC_"
                                    }
                                }
                            }
                        }
                    }
                }
            };

            var json = JsonSerializer.Serialize(payload);
            var content = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(notification.Recipient, content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogWarning("Slack webhook returned {StatusCode}: {Error}", response.StatusCode, error);
            }

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send Slack notification {NotificationId}", notification.Id);
            return false;
        }
    }
}
