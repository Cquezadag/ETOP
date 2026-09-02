using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Commands.DeleteDevice;
using ETOP.Application.Devices.Commands.RegisterDevice;
using ETOP.Application.Devices.Commands.SendCommand;
using ETOP.Application.Devices.Commands.UpdateDevice;
using ETOP.Application.Devices.Ports;
using ETOP.Application.Devices.Queries.GetCommandsByDevice;
using ETOP.Application.Devices.Queries.GetDeviceById;
using ETOP.Application.Devices.Queries.GetDevices;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.ValueObjects;
using ETOP.Infrastructure.Recordings;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DevicesController : ControllerBase
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _currentUser;
    private readonly IAsteriskCallService _callService;
    private readonly ITelemetryRepository _telemetryRepo;

    public DevicesController(ISender sender, ICurrentUserService currentUser, IAsteriskCallService callService, ITelemetryRepository telemetryRepo)
    {
        _sender = sender;
        _callService = callService;
        _currentUser = currentUser;
        _telemetryRepo = telemetryRepo;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet("polling-config")]
    public async Task<IActionResult> GetPollingConfig()
    {
        using var scope = HttpContext.RequestServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var config = await context.Set<ETOP.Domain.Devices.Entities.PollingConfig>().FirstOrDefaultAsync();
        return Ok(config ?? new ETOP.Domain.Devices.Entities.PollingConfig());
    }

    [HttpPut("polling-config")]
    public async Task<IActionResult> UpdatePollingConfig([FromBody] UpdatePollingConfigRequest request)
    {
        using var scope = HttpContext.RequestServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var config = await context.Set<ETOP.Domain.Devices.Entities.PollingConfig>().FirstOrDefaultAsync();

        if (config == null)
        {
            config = new ETOP.Domain.Devices.Entities.PollingConfig
            {
                TenantId = GetTenantId(),
                IdlePollSeconds = request.IdlePollSeconds,
                ActiveCallPollSeconds = request.ActiveCallPollSeconds,
                CsqIdleSeconds = request.CsqIdleSeconds,
                CsqActiveSeconds = request.CsqActiveSeconds,
                CregSeconds = request.CregSeconds,
                CpinSeconds = request.CpinSeconds,
                DeviceInfoSeconds = request.DeviceInfoSeconds
            };
            context.Set<ETOP.Domain.Devices.Entities.PollingConfig>().Add(config);
        }
        else
        {
            config.IdlePollSeconds = request.IdlePollSeconds;
            config.ActiveCallPollSeconds = request.ActiveCallPollSeconds;
            config.CsqIdleSeconds = request.CsqIdleSeconds;
            config.CsqActiveSeconds = request.CsqActiveSeconds;
            config.CregSeconds = request.CregSeconds;
            config.CpinSeconds = request.CpinSeconds;
            config.DeviceInfoSeconds = request.DeviceInfoSeconds;
        }

        await context.SaveChangesAsync();
        return Ok(config);
    }

    [HttpGet]
    public async Task<IActionResult> GetDevices(
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? deviceTypeId = null)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var result = await _sender.Send(new GetDevicesQuery
        {
            TenantId = tenantId,
            SearchTerm = search,
            Status = status,
            DeviceTypeId = deviceTypeId
        });
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetDevice(Guid id)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var result = await _sender.Send(new GetDeviceByIdQuery { DeviceId = id, TenantId = tenantId });
        if (result == null) return NotFound();
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceCommand command)
    {
        if (User.IsInRole("Admin") && command.TargetTenantId.HasValue && command.TargetTenantId.Value != Guid.Empty)
        {
            command.TenantId = command.TargetTenantId.Value;
        }
        else
        {
            command.TenantId = GetTenantId();
        }
        
        var deviceId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetDevice), new { id = deviceId }, new { id = deviceId });
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> UpdateDevice(Guid id, [FromBody] ETOP.Application.Devices.Commands.UpdateDevice.UpdateDeviceCommand command)
    {
        command.DeviceId = id;
        command.TenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var success = await _sender.Send(command);
        if (!success) return NotFound();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> DeleteDevice(Guid id)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        var success = await _sender.Send(new DeleteDeviceCommand { DeviceId = id, TenantId = tenantId });
        if (!success) return NotFound();
        return NoContent();
    }

    [HttpPut("{id:guid}/assign")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> AssignDevice(Guid id, [FromBody] ETOP.Application.Devices.Commands.AssignDevice.AssignDeviceCommand command)
    {
        command.DeviceId = id;
        var success = await _sender.Send(command);
        if (!success) return NotFound();
        return NoContent();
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
        _callService.SetLastCallerInfo(_currentUser.Email ?? "unknown");
        var result = await _sender.Send(new SendCommandCommand
        {
            TenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId(),
            DeviceId = id,
            CommandType = request.CommandType,
            Parameters = request.Parameters,
            CallerInfo = _currentUser.Email
        });
        return Ok(result);
    }

    [HttpGet("global-active-call")]
    public IActionResult GetGlobalActiveCall()
    {
        return Ok(new
        {
            deviceId = _callService.ActiveDeviceId,
            isActive = _callService.IsCallActive,
            channel = _callService.ActiveChannel,
            phoneNumber = _callService.ActivePhoneNumber,
            mixMonitorFile = _callService.ActiveMixMonitorFile,
            startedAt = _callService.IsCallActive && _callService.CallStartedAt.HasValue 
                ? _callService.CallStartedAt.Value.ToString("yyyy-MM-ddTHH:mm:ssZ") 
                : null,
            elapsedSeconds = _callService.IsCallActive && _callService.CallStartedAt.HasValue
                ? (int)(DateTime.UtcNow - _callService.CallStartedAt.Value).TotalSeconds
                : 0
        });
    }

    [HttpGet("{id:guid}/active-call")]
    public IActionResult GetActiveCall(Guid id)
    {
        return Ok(new
        {
            deviceId = _callService.ActiveDeviceId,
            isActive = _callService.IsCallActive && (_callService.ActiveDeviceId == id || _callService.ActiveDeviceId == null),
            channel = _callService.ActiveChannel,
            phoneNumber = _callService.ActivePhoneNumber,
            mixMonitorFile = _callService.ActiveMixMonitorFile,
            startedAt = _callService.IsCallActive && _callService.CallStartedAt.HasValue 
                ? _callService.CallStartedAt.Value.ToString("yyyy-MM-ddTHH:mm:ssZ") 
                : null,
            elapsedSeconds = _callService.IsCallActive && _callService.CallStartedAt.HasValue
                ? (int)(DateTime.UtcNow - _callService.CallStartedAt.Value).TotalSeconds
                : 0
        });
    }

    [HttpGet("{id:guid}/gps")]
    public async Task<IActionResult> GetDeviceGps(Guid id)
    {
        var lat = await _telemetryRepo.GetLatestAsync(id, "gps", "latitude");
        var lon = await _telemetryRepo.GetLatestAsync(id, "gps", "longitude");
        var alt = await _telemetryRepo.GetLatestAsync(id, "gps", "altitude");

        if (lat == null || lon == null)
            return Ok(new { available = false, latitude = (double?)null, longitude = (double?)null, altitude = (double?)null, timestamp = (string?)null });

        return Ok(new
        {
            available = true,
            latitude = lat.Value,
            longitude = lon.Value,
            altitude = alt?.Value,
            timestamp = lat.Timestamp.ToString("yyyy-MM-ddTHH:mm:ssZ")
        });
    }

    [HttpPost("{id:guid}/gps")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> SetDeviceGps(Guid id, [FromBody] SetGpsRequest request)
    {
        var timestamp = DateTime.UtcNow;
        var batch = new List<ETOP.Domain.Devices.Entities.TelemetryStream>
        {
            new(id, "gps", "latitude", request.Latitude, "degrees", timestamp, -90, 90),
            new(id, "gps", "longitude", request.Longitude, "degrees", timestamp, -180, 180)
        };
        if (request.Altitude.HasValue)
            batch.Add(new ETOP.Domain.Devices.Entities.TelemetryStream(id, "gps", "altitude", request.Altitude.Value, "meters", timestamp, 0, 50000));

        await _telemetryRepo.SaveBatchAsync(batch);
        return Ok(new { success = true, timestamp });
    }

    [HttpPost("{id:guid}/gps/refresh")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> RefreshGps(Guid id)
    {
        var result = await _sender.Send(new SendCommandCommand
        {
            TenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId(),
            DeviceId = id,
            CommandType = "GET_GPS"
        });
        return Ok(result);
    }
    [HttpPost("{id:guid}/refresh-info")]
    public async Task<IActionResult> RefreshDeviceInfo(Guid id)
    {
        using var scope = HttpContext.RequestServices.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<IApplicationDbContext>();
        var adapterHost = scope.ServiceProvider.GetRequiredService<ETOP.Application.Devices.Ports.IAdapterHost>();
        var adapterRegistry = scope.ServiceProvider.GetRequiredService<ETOP.Application.Devices.Ports.IAdapterRegistry>();

        var device = await context.Set<Domain.Devices.Entities.Device>().FirstOrDefaultAsync(d => d.Id == id);
        if (device == null) return NotFound();

        var adapterId = device.AdapterId;
        if (string.IsNullOrEmpty(adapterId)) return BadRequest(new { error = "No adapter" });

        var adapterRecord = await adapterRegistry.GetAdapterAsync(adapterId);
        if (adapterRecord == null) return BadRequest(new { error = "Adapter not found" });

        var commands = new[] { "AT+CGSN", "AT+CIMI", "AT+GSN", "AT+CGMI", "AT+CGMM", "AT+COPS?" };
        var results = new Dictionary<string, string>();

        foreach (var cmd in commands)
        {
            try
            {
                // Create fresh adapter and connection for each command
                var adapterInstance = await adapterHost.GetAdapterInstanceAsync(adapterId);
                if (adapterInstance == null) { results[cmd] = ""; continue; }

                var configuration = new AdapterConfiguration(adapterId, device.TenantId, adapterRecord.Configuration?.ProtocolEndpoint ?? string.Empty);
                var connection = await adapterInstance.ConnectAsync(configuration);

                var cmdBytes = System.Text.Encoding.UTF8.GetBytes(cmd);
                var responseBytes = await connection.SendAndReceiveAsync(cmdBytes, TimeSpan.FromSeconds(5), CancellationToken.None);
                var response = System.Text.Encoding.UTF8.GetString(responseBytes);
                var data = response.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Where(l => !l.StartsWith("AT") && l.Trim() != "OK" && l.Trim() != "ERROR")
                    .FirstOrDefault()?.Trim() ?? "";
                results[cmd] = data;
                
                // Small delay between commands
                await Task.Delay(500);
            }
            catch { results[cmd] = ""; }
        }

        var imei = results.GetValueOrDefault("AT+CGSN", "");
        var imsi = results.GetValueOrDefault("AT+CIMI", "").Replace("+CIMI:", "").Replace("\"", "").Trim();
        var manufacturer = results.GetValueOrDefault("AT+CGMI", "");
        var model = results.GetValueOrDefault("AT+CGMM", "");
        var ops = results.GetValueOrDefault("AT+COPS?", "");
        var match = System.Text.RegularExpressions.Regex.Match(ops, @"""(\d+)""");
        var operator_ = match.Success ? match.Groups[1].Value : "";

        device.UpdateDeviceIdentity(
            string.IsNullOrEmpty(imei) ? null : imei,
            string.IsNullOrEmpty(imsi) ? null : imsi,
            string.IsNullOrEmpty(operator_) ? null : operator_,
            string.IsNullOrEmpty(model) ? null : model,
            string.IsNullOrEmpty(manufacturer) ? null : manufacturer);

        await context.SaveChangesAsync();

        return Ok(new
        {
            imei = device.PhoneImei,
            imsi = device.PhoneImsi,
            operator_ = device.NetworkOperator,
            model = device.DeviceModel,
            manufacturer = device.DeviceManufacturer
        });
    }
}

public class SendCommandRequest
{
    public string CommandType { get; set; } = string.Empty;
    public Dictionary<string, object>? Parameters { get; set; }
}

public class SetGpsRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? Altitude { get; set; }
}

public class UpdatePollingConfigRequest
{
    public int IdlePollSeconds { get; set; } = 900;
    public int ActiveCallPollSeconds { get; set; } = 5;
    public int CsqIdleSeconds { get; set; } = 900;
    public int CsqActiveSeconds { get; set; } = 5;
    public int CregSeconds { get; set; } = 1800;
    public int CpinSeconds { get; set; } = 3600;
    public int DeviceInfoSeconds { get; set; } = 3600;
}
