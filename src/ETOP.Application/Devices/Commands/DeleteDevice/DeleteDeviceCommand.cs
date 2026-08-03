using MediatR;

namespace ETOP.Application.Devices.Commands.DeleteDevice;

public class DeleteDeviceCommand : IRequest<bool>
{
    public Guid? TenantId { get; set; }
    public Guid DeviceId { get; set; }
}
