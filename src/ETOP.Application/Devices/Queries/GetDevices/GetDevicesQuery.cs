using MediatR;

namespace ETOP.Application.Devices.Queries.GetDevices;

public class GetDevicesQuery : IRequest<IReadOnlyList<DTOs.DeviceDto>>
{
    public Guid? TenantId { get; set; }
    public string? SearchTerm { get; set; }
    public string? Status { get; set; }
    public string? DeviceTypeId { get; set; }
}
