using ETOP.Domain.Common;

namespace ETOP.Domain.NotificationPreferences.Entities;

public class NotificationPreference : AggregateRoot
{
    public Guid TenantId { get; private set; }
    public string? RuleId { get; private set; }
    public string Channel { get; private set; } = string.Empty;
    public string Recipient { get; private set; } = string.Empty;
    public bool IsEnabled { get; private set; } = true;
    public string? SeverityFilter { get; private set; }

    private NotificationPreference() { }

    public NotificationPreference(
        Guid tenantId,
        string channel,
        string recipient,
        string? ruleId = null,
        string? severityFilter = null)
    {
        TenantId = tenantId;
        Channel = channel;
        Recipient = recipient;
        RuleId = ruleId;
        SeverityFilter = severityFilter;
        IsEnabled = true;
    }

    public void UpdateRecipient(string recipient)
    {
        Recipient = recipient;
    }

    public void UpdateChannel(string channel)
    {
        Channel = channel;
    }

    public void UpdateSeverityFilter(string? severityFilter)
    {
        SeverityFilter = severityFilter;
    }

    public void Enable()
    {
        IsEnabled = true;
    }

    public void Disable()
    {
        IsEnabled = false;
    }

    public void UpdateRule(string? ruleId)
    {
        RuleId = ruleId;
    }
}
