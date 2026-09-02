using ETOP.Domain.Common;

namespace ETOP.Domain.Scheduling.Entities;

public class ScheduledCall : AggregateRoot
{
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int CallDurationSeconds { get; set; }
    public int RestDurationSeconds { get; set; }
    public string ActiveDays { get; set; } = "Mon,Tue,Wed,Thu,Fri,Sat,Sun";
    public string? DayStartTime { get; set; }
    public string? DayEndTime { get; set; }
    public string? Timezone { get; set; }
    public DateTime? LastCallAt { get; set; }
    public DateTime? NextCallAt { get; set; }
    public DateTime? LastExecutionAt { get; set; }
    public int TotalCalls { get; set; }
    public int TotalCallMinutes { get; set; }
    public int FailedCalls { get; set; }
    public string? CreatedBy { get; set; }
}
