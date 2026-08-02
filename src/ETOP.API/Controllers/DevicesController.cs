using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Commands.DeleteDevice;
using ETOP.Application.Devices.Commands.RegisterDevice;
using ETOP.Application.Devices.Commands.SendCommand;
using ETOP.Application.Devices.Commands.UpdateDevice;
using ETOP.Application.Devices.Queries.GetCommandsByDevice;
using ETOP.Application.Devices.Queries.GetDeviceById;
using ETOP.Application.Devices.Queries.GetDevices;
using ETOP.Infrastructure.Recordings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _currentUser;
    private readonly IAsteriskCallService _callService;

    public DevicesController(ISender sender, ICurrentUserService currentUser, IAsteriskCallService callService)
    {
        _sender = sender;
        _callService = callService;
        _currentUser = currentUser;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet]
    public async Task<IActionResult> GetDevices(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? deviceTypeId = null)
    {
        var result = await _sender.Send(new GetDevicesQuery
        {
            TenantId = GetTenantId(),
            SearchTerm = search,
            Status = status,
            DeviceTypeId = deviceTypeId
        });
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDeviceById(Guid id)
    {
        var result = await _sender.Send(new GetDeviceByIdQuery { DeviceId = id, TenantId = GetTenantId() });
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceCommand command)
    {
        command.TenantId = GetTenantId();
        var deviceId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetDeviceById), new { id = deviceId }, new { id = deviceId });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> UpdateDevice(Guid id, [FromBody] UpdateDeviceCommand command)
    {
        if (id != command.DeviceId)
            return BadRequest(new { message = "Device ID in URL does not match request body." });

        command.TenantId = GetTenantId();
        var success = await _sender.Send(command);
        if (!success) return NotFound();
        return Ok();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> DeleteDevice(Guid id)
    {
        var success = await _sender.Send(new DeleteDeviceCommand { TenantId = GetTenantId(), DeviceId = id });
        if (!success) return NotFound();
        return Ok();
    }

    [HttpGet("{id:guid}/commands")]
    public async Task<IActionResult> GetDeviceCommands(
        Guid id,
        [FromQuery] int limit = 50,
        [FromQuery] string? status = null)
    {
        var result = await _sender.Send(new GetCommandsByDeviceQuery
        {
            TenantId = GetTenantId(),
            DeviceId = id,
            Limit = limit,
            Status = status
        });
        return Ok(result);
    }

    [HttpPost("{id:guid}/commands")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> SendCommand(Guid id, [FromBody] SendCommandRequest request)
    {
        var result = await _sender.Send(new SendCommandCommand
        {
            TenantId = GetTenantId(),
            DeviceId = id,
            CommandType = request.CommandType,
            Parameters = request.Parameters
        });
        return Ok(result);
    }

    [HttpGet("{id:guid}/active-call")]
    public IActionResult GetActiveCall(Guid id)
    {
        return Ok(new
        {
            deviceId = id,
            isActive = _callService.IsCallActive,
            channel = _callService.ActiveChannel,
            phoneNumber = _callService.ActivePhoneNumber,
            startedAt = _callService.IsCallActive && _callService.CallStartedAt.HasValue 
                ? _callService.CallStartedAt.Value.ToString("yyyy-MM-ddTHH:mm:ssZ") 
                : null,
            elapsedSeconds = _callService.IsCallActive && _callService.CallStartedAt.HasValue
                ? (int)(DateTime.UtcNow - _callService.CallStartedAt.Value).TotalSeconds
                : 0
        });
    }
}

public class SendCommandRequest
{
    public string CommandType { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
}
