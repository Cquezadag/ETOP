using ETOP.Domain.Common;

namespace ETOP.Domain.Incidents.Events;

public class IncidentCreatedEvent : DomainEvent
{
    public override string EventType => "IncidentCreated";
    public Guid IncidentId { get; }
    public Guid TenantId { get; }
    public Guid DeviceId { get; }
    public string Title { get; }
    public string Severity { get; }

    public IncidentCreatedEvent(Guid incidentId, Guid tenantId, Guid deviceId, string title, string severity)
    {
        IncidentId = incidentId;
        TenantId = tenantId;
        DeviceId = deviceId;
        Title = title;
        Severity = severity;
    }
}

public class IncidentAcknowledgedEvent : DomainEvent
{
    public override string EventType => "IncidentAcknowledged";
    public Guid IncidentId { get; }
    public Guid TenantId { get; }

    public IncidentAcknowledgedEvent(Guid incidentId, Guid tenantId)
    {
        IncidentId = incidentId;
        TenantId = tenantId;
    }
}

public class IncidentInvestigatingEvent : DomainEvent
{
    public override string EventType => "IncidentInvestigating";
    public Guid IncidentId { get; }
    public Guid TenantId { get; }

    public IncidentInvestigatingEvent(Guid incidentId, Guid tenantId)
    {
        IncidentId = incidentId;
        TenantId = tenantId;
    }
}

public class IncidentResolvedEvent : DomainEvent
{
    public override string EventType => "IncidentResolved";
    public Guid IncidentId { get; }
    public Guid TenantId { get; }
    public string? Resolution { get; }

    public IncidentResolvedEvent(Guid incidentId, Guid tenantId, string? resolution)
    {
        IncidentId = incidentId;
        TenantId = tenantId;
        Resolution = resolution;
    }
}

public class IncidentClosedEvent : DomainEvent
{
    public override string EventType => "IncidentClosed";
    public Guid IncidentId { get; }
    public Guid TenantId { get; }

    public IncidentClosedEvent(Guid incidentId, Guid tenantId)
    {
        IncidentId = incidentId;
        TenantId = tenantId;
    }
}
