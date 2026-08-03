using MediatR;

namespace ETOP.Application.Devices.Commands.AssignDevice;

public class AssignDeviceCommand : IRequest<bool>
{
    public Guid DeviceId { get; set; }
    public Guid TargetTenantId { get; set; }
}
