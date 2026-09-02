using MediatR;

namespace ETOP.Application.Devices.Commands.SendCommand;

public class SendCommandCommand : IRequest<SendCommandResult>
{
    public Guid? TenantId { get; set; }
    public Guid DeviceId { get; set; }
    public string CommandType { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
    public string? CallerInfo { get; set; }
}

public class SendCommandResult
{
    public Guid CommandId { get; set; }
    public bool Success { get; set; }
    public string? Output { get; set; }
    public string? Error { get; set; }
    public string? ErrorCode { get; set; }
    public TimeSpan? Duration { get; set; }
}
