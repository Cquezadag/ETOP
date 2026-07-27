using ETOP.Domain.Common;

namespace ETOP.Alerting.Events;

public class DeviceOfflineDetectedEvent : DomainEvent
{
    public override string EventType => "DeviceOfflineDetected";
    public Guid TenantId { get; }
    public Guid DeviceId { get; }
    public DateTime LastSeenAt { get; }
    public TimeSpan OfflineDuration { get; }

    public DeviceOfflineDetectedEvent(Guid tenantId, Guid deviceId, DateTime lastSeenAt, TimeSpan offlineDuration)
    {
        TenantId = tenantId;
        DeviceId = deviceId;
        LastSeenAt = lastSeenAt;
        OfflineDuration = offlineDuration;
    }
}
