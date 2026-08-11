using ETOP.Domain.Common;

namespace ETOP.Domain.Devices.Entities;

public class PollingConfig : Entity
{
    public Guid TenantId { get; set; }
    public int IdlePollSeconds { get; set; } = 900;
    public int ActiveCallPollSeconds { get; set; } = 5;
    public int CsqIdleSeconds { get; set; } = 900;
    public int CsqActiveSeconds { get; set; } = 5;
    public int CregSeconds { get; set; } = 1800;
    public int CpinSeconds { get; set; } = 3600;
    public int DeviceInfoSeconds { get; set; } = 3600;
}
