using ETOP.Domain.Common;
using ETOP.Domain.Incidents.Enums;
using ETOP.Domain.Incidents.Events;

namespace ETOP.Domain.Incidents.Entities;

public class Incident : AggregateRoot
{
    public Guid TenantId { get; }
    public Guid DeviceId { get; }
    public string Title { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public string Severity { get; private set; } = "Medium";
    public IncidentStatus Status { get; private set; } = IncidentStatus.Open;
    public string? RuleId { get; private set; }
    public DateTime? AcknowledgedAt { get; private set; }
    public DateTime? ResolvedAt { get; private set; }
    public string? Resolution { get; private set; }

    private Incident() { }

    public Incident(
        Guid tenantId,
        Guid deviceId,
        string title,
        string description,
        string severity,
        string? ruleId = null)
    {
        TenantId = tenantId;
        DeviceId = deviceId;
        Title = title;
        Description = description;
        Severity = severity;
        RuleId = ruleId;
        Status = IncidentStatus.Open;

        AddDomainEvent(new IncidentCreatedEvent(Id, tenantId, deviceId, title, severity));
    }

    public void Acknowledge()
    {
        if (Status != IncidentStatus.Open)
            throw new InvalidOperationException($"Cannot acknowledge incident in '{Status}' status. Must be 'Open'.");

        Status = IncidentStatus.Acknowledged;
        AcknowledgedAt = DateTime.UtcNow;

        AddDomainEvent(new IncidentAcknowledgedEvent(Id, TenantId));
    }

    public void StartInvestigation()
    {
        if (Status != IncidentStatus.Acknowledged)
            throw new InvalidOperationException($"Cannot start investigation for incident in '{Status}' status. Must be 'Acknowledged'.");

        Status = IncidentStatus.Investigating;

        AddDomainEvent(new IncidentInvestigatingEvent(Id, TenantId));
    }

    public void Resolve(string? resolution = null)
    {
        if (Status == IncidentStatus.Resolved || Status == IncidentStatus.Closed)
            throw new InvalidOperationException($"Cannot resolve incident in '{Status}' status. Already resolved or closed.");

        Status = IncidentStatus.Resolved;
        ResolvedAt = DateTime.UtcNow;
        Resolution = resolution;

        AddDomainEvent(new IncidentResolvedEvent(Id, TenantId, resolution));
    }

    public void Close()
    {
        if (Status != IncidentStatus.Resolved)
            throw new InvalidOperationException($"Cannot close incident in '{Status}' status. Must be 'Resolved'.");

        Status = IncidentStatus.Closed;

        AddDomainEvent(new IncidentClosedEvent(Id, TenantId));
    }

    public void UpdateTitle(string title)
    {
        Title = title;
    }

    public void UpdateDescription(string description)
    {
        Description = description;
    }
}
