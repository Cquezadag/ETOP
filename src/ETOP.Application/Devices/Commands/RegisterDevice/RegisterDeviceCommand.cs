using MediatR;

namespace ETOP.Application.Devices.Commands.RegisterDevice;

public class RegisterDeviceCommand : IRequest<Guid>
{
    public Guid TenantId { get; set; }
    public string DeviceName { get; set; } = string.Empty;
    public string SerialNumber { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string FirmwareVersion { get; set; } = string.Empty;
    public string Manufacturer { get; set; } = string.Empty;
    public string DeviceTypeId { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? AdapterId { get; set; }
    public Guid? TargetTenantId { get; set; }
}
