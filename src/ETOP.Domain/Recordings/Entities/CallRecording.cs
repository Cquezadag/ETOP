using ETOP.Domain.Common;

namespace ETOP.Domain.Recordings.Entities;

public class CallRecording : AuditableEntity
{
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Direction { get; set; } = "Outbound";
    public DateTime StartedAt { get; set; }
    public DateTime? EndedAt { get; set; }
    public int? DurationSeconds { get; set; }
    public string Status { get; set; } = "Recording";
    public string? AsteriskChannel { get; set; }
    public string? AsteriskUniqueId { get; set; }
    public string? RecordingPath { get; set; }
    public long FileSizeBytes { get; set; }
    public string Format { get; set; } = "wav";
    public int SampleRate { get; set; } = 8000;
    public string? Notes { get; set; }
    public string? CallerInfo { get; set; }
}
