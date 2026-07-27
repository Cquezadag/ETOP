using ETOP.Application.Devices.Ports;
using ETOP.Application.Telemetry;
using ETOP.Domain.Devices.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly ITelemetryIngestionService _ingestionService;

    public TelemetryController(
        ITelemetryRepository repository,
        ITelemetryIngestionService ingestionService)
    {
        _repository = repository;
        _ingestionService = ingestionService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TelemetryDto>>> GetTelemetry(
        [FromQuery] Guid deviceId,
        [FromQuery] string? streamName = null,
        [FromQuery] DateTime? from = null,
        [FromQuery] DateTime? to = null,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<TelemetryStream> telemetry;

        if (!string.IsNullOrEmpty(streamName))
        {
            telemetry = await _repository.GetByStreamAsync(deviceId, streamName, from, to, limit, cancellationToken);
        }
        else
        {
            telemetry = await _repository.GetByDeviceIdAsync(deviceId, from, to, limit, cancellationToken);
        }

        var dtos = telemetry.Select(t => new TelemetryDto
        {
            Id = t.Id,
            DeviceId = t.DeviceId,
            StreamName = t.StreamName,
            MetricName = t.MetricName,
            Unit = t.Unit,
            Value = t.Value,
            Timestamp = t.Timestamp,
            ValidationStatus = t.ValidationStatus.ToString()
        }).ToList();

        return Ok(dtos);
    }

    [HttpGet("latest")]
    public async Task<ActionResult<IReadOnlyList<TelemetryDto>>> GetLatestTelemetry(
        [FromQuery] Guid deviceId,
        CancellationToken cancellationToken = default)
    {
        var telemetry = await _repository.GetLatestBatchAsync(deviceId, cancellationToken);

        var dtos = telemetry.Select(t => new TelemetryDto
        {
            Id = t.Id,
            DeviceId = t.DeviceId,
            StreamName = t.StreamName,
            MetricName = t.MetricName,
            Unit = t.Unit,
            Value = t.Value,
            Timestamp = t.Timestamp,
            ValidationStatus = t.ValidationStatus.ToString()
        }).ToList();

        return Ok(dtos);
    }

    [HttpPost]
    public async Task<ActionResult<TelemetryDto>> IngestTelemetry(
        [FromBody] IngestTelemetryRequest request,
        CancellationToken cancellationToken = default)
    {
        var telemetry = new TelemetryStream(
            request.DeviceId,
            request.StreamName,
            request.MetricName,
            request.Value,
            request.Unit,
            request.Timestamp ?? DateTime.UtcNow);

        var status = await _ingestionService.IngestAsync(request.DeviceId, telemetry, cancellationToken);

        if (status != Domain.Devices.Enums.TelemetryNormalizationStatus.Valid)
        {
            return BadRequest(new { Status = status.ToString(), Message = "Telemetry validation failed" });
        }

        return Ok(new TelemetryDto
        {
            Id = telemetry.Id,
            DeviceId = telemetry.DeviceId,
            StreamName = telemetry.StreamName,
            MetricName = telemetry.MetricName,
            Unit = telemetry.Unit,
            Value = telemetry.Value,
            Timestamp = telemetry.Timestamp,
            ValidationStatus = telemetry.ValidationStatus.ToString()
        });
    }
}

public class IngestTelemetryRequest
{
    public Guid DeviceId { get; init; }
    public string StreamName { get; init; } = string.Empty;
    public string MetricName { get; init; } = string.Empty;
    public double Value { get; init; }
    public string Unit { get; init; } = string.Empty;
    public DateTime? Timestamp { get; init; }
}
