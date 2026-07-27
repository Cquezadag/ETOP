using ETOP.Application.NotificationPreferences;
using ETOP.Application.Notifications;
using ETOP.Domain.NotificationPreferences.Entities;
using ETOP.Infrastructure.Services.Telemetry;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace ETOP.Tests.UnitTests.Alerting;

public class ConsoleNotificationChannelTests
{
    [Fact]
    public void ChannelName_ShouldBeConsole()
    {
        var channel = new ConsoleNotificationChannel();
        Assert.Equal("Console", channel.ChannelName);
    }

    [Fact]
    public async Task SendAsync_ShouldReturnTrue()
    {
        var channel = new ConsoleNotificationChannel();
        var notification = new Notification
        {
            TenantId = Guid.NewGuid(),
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test Alert",
            Body = "This is a test alert",
            Severity = "High"
        };

        var result = await channel.SendAsync(notification);

        Assert.True(result);
    }
}

public class EmailNotificationChannelTests
{
    [Fact]
    public void ChannelName_ShouldBeEmail()
    {
        var logger = new Mock<ILogger<EmailNotificationChannel>>();
        var channel = new EmailNotificationChannel(
            new System.Net.Mail.SmtpClient("localhost"),
            "noreply@etop.local",
            logger.Object);

        Assert.Equal("Email", channel.ChannelName);
    }
}

public class SlackNotificationChannelTests
{
    [Fact]
    public void ChannelName_ShouldBeSlack()
    {
        var logger = new Mock<ILogger<SlackNotificationChannel>>();
        var httpClient = new HttpClient();
        var channel = new SlackNotificationChannel(httpClient, logger.Object);

        Assert.Equal("Slack", channel.ChannelName);
    }
}

public class WebhookNotificationChannelTests
{
    [Fact]
    public void ChannelName_ShouldBeWebhook()
    {
        var logger = new Mock<ILogger<WebhookNotificationChannel>>();
        var httpClient = new HttpClient();
        var channel = new WebhookNotificationChannel(httpClient, "https://example.com/webhook", logger.Object);

        Assert.Equal("Webhook", channel.ChannelName);
    }
}

public class NotificationServiceRoutingTests
{
    [Fact]
    public async Task SendNotificationAsync_ShouldUseDefaultChannel_WhenNoPreferencesExist()
    {
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>());

        var mockChannel = new Mock<INotificationChannel>();
        mockChannel.Setup(c => c.ChannelName).Returns("Console");
        mockChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(mockChannel.Object);

        var notification = new Notification
        {
            TenantId = Guid.NewGuid(),
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test",
            Body = "Test",
            Severity = "Info"
        };

        await service.SendNotificationAsync(notification);

        mockChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.Channel == "Console"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendNotificationAsync_ShouldUsePreferences_WhenTheyExist()
    {
        var tenantId = Guid.NewGuid();
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantId, "Email", "admin@etop.local")
            });

        var emailChannel = new Mock<INotificationChannel>();
        emailChannel.Setup(c => c.ChannelName).Returns("Email");
        emailChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var consoleChannel = new Mock<INotificationChannel>();
        consoleChannel.Setup(c => c.ChannelName).Returns("Console");

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(emailChannel.Object);
        service.RegisterChannel(consoleChannel.Object);

        var notification = new Notification
        {
            TenantId = tenantId,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test",
            Body = "Test",
            Severity = "High",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "TEST_RULE" }
        };

        await service.SendNotificationAsync(notification);

        emailChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.Channel == "Email" && n.Recipient == "admin@etop.local"),
            It.IsAny<CancellationToken>()), Times.Once);

        consoleChannel.Verify(c => c.SendAsync(
            It.IsAny<Notification>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendNotificationAsync_ShouldFanOut_WhenMultiplePreferencesExist()
    {
        var tenantId = Guid.NewGuid();
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantId, "Email", "admin@etop.local"),
                new NotificationPreference(tenantId, "Slack", "https://hooks.slack.com/services/xxx")
            });

        var emailChannel = new Mock<INotificationChannel>();
        emailChannel.Setup(c => c.ChannelName).Returns("Email");
        emailChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var slackChannel = new Mock<INotificationChannel>();
        slackChannel.Setup(c => c.ChannelName).Returns("Slack");
        slackChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(emailChannel.Object);
        service.RegisterChannel(slackChannel.Object);

        var notification = new Notification
        {
            TenantId = tenantId,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test",
            Body = "Test",
            Severity = "Critical",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "TEST_RULE" }
        };

        await service.SendNotificationAsync(notification);

        emailChannel.Verify(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Once);
        slackChannel.Verify(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendNotificationAsync_ShouldNotSendToUnregisteredChannel()
    {
        var tenantId = Guid.NewGuid();
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantId, "Sms", "+1234567890")
            });

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        var notification = new Notification
        {
            TenantId = tenantId,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test",
            Body = "Test",
            Severity = "Medium",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "TEST_RULE" }
        };

        await service.SendNotificationAsync(notification);

        Assert.False(notification.IsSent);
    }
}

public class NotificationChannelEnumTests
{
    [Theory]
    [InlineData(NotificationChannelType.Console)]
    [InlineData(NotificationChannelType.Webhook)]
    [InlineData(NotificationChannelType.Email)]
    [InlineData(NotificationChannelType.Slack)]
    public void NotificationChannelType_ShouldHaveAllExpectedValues(NotificationChannelType channel)
    {
        Assert.True(Enum.IsDefined(typeof(NotificationChannelType), channel));
    }

    [Fact]
    public void NotificationChannelType_ShouldHaveFourValues()
    {
        Assert.Equal(4, Enum.GetValues(typeof(NotificationChannelType)).Length);
    }
}

public class TenantIsolationTests
{
    [Fact]
    public async Task SendNotificationAsync_TenantAAlert_ShouldNotReachTenantB()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var mockPreferenceService = new Mock<INotificationPreferenceService>();

        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantA, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantA, "Email", "admin@tenantA.com")
            });

        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantB, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>());

        var emailChannel = new Mock<INotificationChannel>();
        emailChannel.Setup(c => c.ChannelName).Returns("Email");
        emailChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var consoleChannel = new Mock<INotificationChannel>();
        consoleChannel.Setup(c => c.ChannelName).Returns("Console");
        consoleChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(emailChannel.Object);
        service.RegisterChannel(consoleChannel.Object);

        var notificationA = new Notification
        {
            TenantId = tenantA,
            Channel = "Console",
            Recipient = "admin@tenantA.com",
            Subject = "Tenant A Alert",
            Body = "Alert for Tenant A",
            Severity = "High",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE_A" }
        };

        await service.SendNotificationAsync(notificationA);

        emailChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantA && n.Recipient == "admin@tenantA.com"),
            It.IsAny<CancellationToken>()), Times.Once);

        emailChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantB),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task SendNotificationAsync_TenantBNoPreferences_ShouldUseDefaultChannel()
    {
        var tenantB = Guid.NewGuid();

        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantB, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>());

        var consoleChannel = new Mock<INotificationChannel>();
        consoleChannel.Setup(c => c.ChannelName).Returns("Console");
        consoleChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(consoleChannel.Object);

        var notification = new Notification
        {
            TenantId = tenantB,
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Tenant B Alert",
            Body = "Alert for Tenant B",
            Severity = "Medium",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE_B" }
        };

        await service.SendNotificationAsync(notification);

        consoleChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantB && n.Channel == "Console"),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task SendNotificationAsync_DifferentTenants_ShouldUseSeparatePreferences()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();

        var mockPreferenceService = new Mock<INotificationPreferenceService>();

        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantA, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantA, "Email", "admin@tenantA.com")
            });

        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantB, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantB, "Slack", "https://hooks.slack.com/tenantB")
            });

        var emailChannel = new Mock<INotificationChannel>();
        emailChannel.Setup(c => c.ChannelName).Returns("Email");
        emailChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var slackChannel = new Mock<INotificationChannel>();
        slackChannel.Setup(c => c.ChannelName).Returns("Slack");
        slackChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(emailChannel.Object);
        service.RegisterChannel(slackChannel.Object);

        var notificationA = new Notification
        {
            TenantId = tenantA,
            Channel = "Console",
            Recipient = "admin@tenantA.com",
            Subject = "Alert A",
            Body = "Body A",
            Severity = "High",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE" }
        };

        var notificationB = new Notification
        {
            TenantId = tenantB,
            Channel = "Console",
            Recipient = "https://hooks.slack.com/tenantB",
            Subject = "Alert B",
            Body = "Body B",
            Severity = "Critical",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE" }
        };

        await service.SendNotificationAsync(notificationA);
        await service.SendNotificationAsync(notificationB);

        emailChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantA && n.Recipient == "admin@tenantA.com"),
            It.IsAny<CancellationToken>()), Times.Once);

        slackChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantB && n.Recipient == "https://hooks.slack.com/tenantB"),
            It.IsAny<CancellationToken>()), Times.Once);

        emailChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantB),
            It.IsAny<CancellationToken>()), Times.Never);

        slackChannel.Verify(c => c.SendAsync(
            It.Is<Notification>(n => n.TenantId == tenantA),
            It.IsAny<CancellationToken>()), Times.Never);
    }
}

public class ChannelFallbackTests
{
    [Fact]
    public async Task SendNotificationAsync_WhenChannelNotRegistered_ShouldNotSend()
    {
        var tenantId = Guid.NewGuid();
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>());

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        var notification = new Notification
        {
            TenantId = tenantId,
            Channel = "NonExistent",
            Recipient = "test@test.com",
            Subject = "Test",
            Body = "Test",
            Severity = "High",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE" }
        };

        await service.SendNotificationAsync(notification);

        Assert.False(notification.IsSent);
        Assert.Null(notification.SentAt);
    }

    [Fact]
    public async Task SendNotificationAsync_MultiplePreferences_MixedRegistered_ShouldOnlySendToRegistered()
    {
        var tenantId = Guid.NewGuid();
        var mockPreferenceService = new Mock<INotificationPreferenceService>();
        mockPreferenceService
            .Setup(s => s.GetPreferencesForRuleAsync(tenantId, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<NotificationPreference>
            {
                new NotificationPreference(tenantId, "Email", "admin@test.com"),
                new NotificationPreference(tenantId, "Sms", "+1234567890"),
                new NotificationPreference(tenantId, "Slack", "https://hooks.slack.com/xxx")
            });

        var emailChannel = new Mock<INotificationChannel>();
        emailChannel.Setup(c => c.ChannelName).Returns("Email");
        emailChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var slackChannel = new Mock<INotificationChannel>();
        slackChannel.Setup(c => c.ChannelName).Returns("Slack");
        slackChannel.Setup(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        var service = new NotificationService(
            mockPreferenceService.Object,
            new Mock<ILogger<NotificationService>>().Object);

        service.RegisterChannel(emailChannel.Object);
        service.RegisterChannel(slackChannel.Object);

        var notification = new Notification
        {
            TenantId = tenantId,
            Channel = "Console",
            Recipient = "admin@test.com",
            Subject = "Test",
            Body = "Test",
            Severity = "High",
            Metadata = new Dictionary<string, string> { ["ruleId"] = "RULE" }
        };

        await service.SendNotificationAsync(notification);

        emailChannel.Verify(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Once);
        slackChannel.Verify(c => c.SendAsync(It.IsAny<Notification>(), It.IsAny<CancellationToken>()), Times.Once);
        Assert.True(notification.IsSent);
    }
}

public class SeverityFilterTests
{
    [Theory]
    [InlineData("Critical")]
    [InlineData("High")]
    [InlineData("Medium")]
    [InlineData("Low")]
    [InlineData("Info")]
    public void Notification_ShouldAcceptAllSeverities(string severity)
    {
        var notification = new Notification
        {
            TenantId = Guid.NewGuid(),
            Channel = "Console",
            Recipient = "admin@etop.local",
            Subject = "Test",
            Body = "Test",
            Severity = severity
        };

        Assert.Equal(severity, notification.Severity);
    }
}
