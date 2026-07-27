using ETOP.Domain.Common;

namespace ETOP.Alerting.Events;

public class SignalQualityChangedEvent : DomainEvent
{
    public override string EventType => "SignalQualityChanged";
    public Guid TenantId { get; }
    public Guid DeviceId { get; }
    public double PreviousRssi { get; }
    public double CurrentRssi { get; }
    public string QualityLevel { get; }

    public SignalQualityChangedEvent(
        Guid tenantId, Guid deviceId, double previousRssi, double currentRssi, string qualityLevel)
    {
        TenantId = tenantId;
        DeviceId = deviceId;
        PreviousRssi = previousRssi;
        CurrentRssi = currentRssi;
        QualityLevel = qualityLevel;
    }
}
