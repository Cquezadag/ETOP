using ETOP.Domain.Common;

namespace ETOP.Domain.Scheduling.Entities;

public class ScheduledCallExecution : AuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public Guid ScheduledCallId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public DateTime ScheduledAt { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public string Status { get; set; } = "Pending";
    public string? AsteriskChannel { get; set; }
    public Guid? RecordingId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? ErrorCode { get; set; }
}
