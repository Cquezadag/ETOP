using MediatR;

namespace ETOP.Application.Devices.Queries.GetCommandsByDevice;

public class GetCommandsByDeviceQuery : IRequest<List<CommandHistoryDto>>
{
    public Guid TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public int Limit { get; set; } = 50;
    public string? Status { get; set; }
}
