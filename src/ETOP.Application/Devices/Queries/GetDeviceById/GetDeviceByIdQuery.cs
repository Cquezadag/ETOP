using MediatR;

namespace ETOP.Application.Devices.Queries.GetDeviceById;

public class GetDeviceByIdQuery : IRequest<DTOs.DeviceDetailsPageDto?>
{
    public Guid? TenantId { get; set; }
    public Guid DeviceId { get; set; }
}
