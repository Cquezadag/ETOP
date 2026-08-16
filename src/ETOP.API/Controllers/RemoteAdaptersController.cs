using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ETOP.Application.Devices.Ports;
using ETOP.Domain.Devices.Entities;
using System.Security.Cryptography;
using System.Text;

namespace ETOP.API.Controllers;

/// <summary>
/// API Controller for remote ESP32 adapters.
/// Uses API key authentication for IoT devices.
/// </summary>
[ApiController]
[Route("api/remote-adapters")]
public class RemoteAdaptersController : ControllerBase
{
    private readonly ITelemetryIngestionService _telemetryIngestion;
    private readonly ILogger<RemoteAdaptersController> _logger;
    
    // In-memory store for registered remote adapters
    private static readonly Dictionary<string, RemoteAdapterInfo> _registeredAdapters = new();
    private static readonly Dictionary<string, Queue<PendingCommand>> _pendingCommands = new();
    private static readonly Dictionary<string, string> _apiKeys = new(); // deviceId -> apiKey
    private static readonly object _lock = new();
    
    // API Key prefix for identification
    private const string API_KEY_PREFIX = "etop-remote-";
    
    public RemoteAdaptersController(
        ITelemetryIngestionService telemetryIngestion,
        ILogger<RemoteAdaptersController> logger)
    {
        _telemetryIngestion = telemetryIngestion;
        _logger = logger;
    }
    
    /// <summary>
    /// Generate a new API key for a remote adapter.
    /// This should be called by an admin to provision a new adapter.
    /// </summary>
    [HttpPost("generate-key")]
    [Authorize(Roles = "Admin")]
    public IActionResult GenerateApiKey([FromBody] GenerateKeyRequest request)
    {
        if (string.IsNullOrEmpty(request.DeviceId))
        {
            return BadRequest(new { success = false, message = "Device ID is required" });
        }
        
        // Generate a secure API key
        string apiKey = GenerateSecureApiKey(request.DeviceId);
        
        lock (_lock)
        {
            _apiKeys[request.DeviceId] = apiKey;
        }
        
        _logger.LogInformation("API key generated for device {DeviceId}", request.DeviceId);
        
        return Ok(new { 
            success = true, 
            deviceId = request.DeviceId,
            apiKey = apiKey,
            message = "Save this API key securely. It will not be shown again."
        });
    }
    
    /// <summary>
    /// Register a remote adapter with the API (requires API key).
    /// </summary>
    [HttpPost("register")]
    public IActionResult Register([FromBody] RegisterAdapterRequest request)
    {
        // Validate API key
        if (!ValidateApiKey(request.DeviceId, request.ApiKey))
        {
            _logger.LogWarning("Invalid API key for device {DeviceId}", request.DeviceId);
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        _logger.LogInformation("Remote adapter registering: {DeviceId}", request.DeviceId);
        
        lock (_lock)
        {
            _registeredAdapters[request.DeviceId] = new RemoteAdapterInfo
            {
                DeviceId = request.DeviceId,
                DeviceName = request.DeviceName,
                AdapterType = request.AdapterType,
                FirmwareVersion = request.FirmwareVersion,
                Capabilities = request.Capabilities,
                LastHeartbeat = DateTime.UtcNow,
                IsOnline = true
            };
            
            if (!_pendingCommands.ContainsKey(request.DeviceId))
            {
                _pendingCommands[request.DeviceId] = new Queue<PendingCommand>();
            }
        }
        
        return Ok(new { success = true, message = "Adapter registered successfully" });
    }
    
    /// <summary>
    /// Send heartbeat from remote adapter (requires API key).
    /// </summary>
    [HttpPost("heartbeat")]
    public IActionResult Heartbeat([FromBody] HeartbeatRequest request)
    {
        // Validate API key
        if (!ValidateApiKey(request.DeviceId, request.ApiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        lock (_lock)
        {
            if (_registeredAdapters.TryGetValue(request.DeviceId, out var adapter))
            {
                adapter.LastHeartbeat = DateTime.UtcNow;
                adapter.IsOnline = true;
            }
        }
        
        return Ok(new { success = true });
    }
    
    /// <summary>
    /// Poll for pending commands for a device (requires API key).
    /// </summary>
    [HttpGet("{deviceId}/commands")]
    public IActionResult PollCommands(string deviceId, [FromQuery] string apiKey)
    {
        // Validate API key
        if (!ValidateApiKey(deviceId, apiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        List<PendingCommand> commands;
        
        lock (_lock)
        {
            if (!_pendingCommands.TryGetValue(deviceId, out var queue))
            {
                return Ok(new { success = true, commands = Array.Empty<object>() });
            }
            
            commands = new List<PendingCommand>();
            while (queue.Count > 0)
            {
                commands.Add(queue.Dequeue());
            }
        }
        
        return Ok(new { success = true, commands });
    }
    
    /// <summary>
    /// Send command response from remote adapter (requires API key).
    /// </summary>
    [HttpPost("{deviceId}/commands/{commandId}/response")]
    public IActionResult CommandResponse(string deviceId, string commandId, [FromBody] CommandResponseRequest request)
    {
        // Validate API key
        if (!ValidateApiKey(deviceId, request.ApiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        _logger.LogInformation("Command response received: {CommandId} for device {DeviceId}, success={Success}", 
            commandId, deviceId, request.Success);
        
        return Ok(new { success = true });
    }
    
    /// <summary>
    /// Push telemetry data from remote adapter (requires API key).
    /// </summary>
    [HttpPost("{deviceId}/telemetry")]
    public async Task<IActionResult> PushTelemetry(string deviceId, [FromBody] TelemetryPushRequest request)
    {
        // Validate API key
        if (!ValidateApiKey(deviceId, request.ApiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        _logger.LogDebug("Telemetry received from {DeviceId}: {StreamName}.{MetricName} = {Value}", 
            deviceId, request.StreamName, request.MetricName, request.Value);
        
        if (!Guid.TryParse(deviceId, out var deviceGuid))
        {
            return BadRequest(new { success = false, message = "Invalid device ID" });
        }
        
        var timestamp = DateTime.UtcNow;
        if (!string.IsNullOrEmpty(request.Timestamp) && long.TryParse(request.Timestamp, out var millis))
        {
            timestamp = new DateTime(1970, 1, 1).AddMilliseconds(millis);
        }
        
        var telemetry = new TelemetryStream(
            deviceGuid,
            request.StreamName,
            request.MetricName,
            request.Value,
            request.Unit,
            timestamp,
            0,
            request.Unit == "rssi" ? 31 : 100);
        
        var status = await _telemetryIngestion.IngestAsync(deviceGuid, telemetry);
        
        if (status != Domain.Devices.Enums.TelemetryNormalizationStatus.Valid)
        {
            _logger.LogWarning("Telemetry validation failed for device {DeviceId}: {Status}", deviceId, status);
        }
        
        return Ok(new { success = true });
    }
    
    /// <summary>
    /// Push batch telemetry data from remote adapter (requires API key).
    /// </summary>
    [HttpPost("{deviceId}/telemetry/batch")]
    public async Task<IActionResult> PushTelemetryBatch(string deviceId, [FromBody] TelemetryBatchPushRequest request)
    {
        // Validate API key
        if (!ValidateApiKey(deviceId, request.ApiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        _logger.LogDebug("Telemetry batch received from {DeviceId}: {Count} points", 
            deviceId, request.Telemetry?.Count ?? 0);
        
        if (!Guid.TryParse(deviceId, out var deviceGuid))
        {
            return BadRequest(new { success = false, message = "Invalid device ID" });
        }
        
        if (request.Telemetry == null || request.Telemetry.Count == 0)
        {
            return Ok(new { success = true });
        }
        
        var batch = new List<TelemetryStream>();
        var timestamp = DateTime.UtcNow;
        
        foreach (var point in request.Telemetry)
        {
            var pointTimestamp = timestamp;
            if (!string.IsNullOrEmpty(point.Timestamp) && long.TryParse(point.Timestamp, out var millis))
            {
                pointTimestamp = new DateTime(1970, 1, 1).AddMilliseconds(millis);
            }
            
            batch.Add(new TelemetryStream(
                deviceGuid,
                point.StreamName,
                point.MetricName,
                point.Value,
                point.Unit,
                pointTimestamp,
                0,
                point.Unit == "rssi" ? 31 : 100));
        }
        
        await _telemetryIngestion.IngestBatchAsync(deviceGuid, batch);
        
        return Ok(new { success = true });
    }
    
    /// <summary>
    /// Get device status for remote adapter (requires API key).
    /// </summary>
    [HttpGet("{deviceId}/status")]
    public IActionResult GetDeviceStatus(string deviceId, [FromQuery] string apiKey)
    {
        // Validate API key
        if (!ValidateApiKey(deviceId, apiKey))
        {
            return Unauthorized(new { success = false, message = "Invalid API key" });
        }
        
        lock (_lock)
        {
            if (_registeredAdapters.TryGetValue(deviceId, out var adapter))
            {
                return Ok(new { 
                    success = true, 
                    status = new 
                    {
                        adapter.DeviceId,
                        adapter.DeviceName,
                        adapter.IsOnline,
                        adapter.LastHeartbeat,
                        adapter.FirmwareVersion,
                        PendingCommands = _pendingCommands.ContainsKey(deviceId) 
                            ? _pendingCommands[deviceId].Count 
                            : 0
                    }
                });
            }
        }
        
        return Ok(new { success = false, message = "Device not found" });
    }
    
    /// <summary>
    /// Queue a command for a remote adapter (admin only, requires JWT).
    /// </summary>
    [HttpPost("{deviceId}/queue-command")]
    [Authorize(Roles = "Admin,Operator")]
    public IActionResult QueueCommand(string deviceId, [FromBody] QueueCommandRequest request)
    {
        _logger.LogInformation("Queuing command for remote device {DeviceId}: {CommandType}", 
            deviceId, request.CommandType);
        
        lock (_lock)
        {
            if (!_pendingCommands.ContainsKey(deviceId))
            {
                _pendingCommands[deviceId] = new Queue<PendingCommand>();
            }
            
            _pendingCommands[deviceId].Enqueue(new PendingCommand
            {
                Id = Guid.NewGuid().ToString(),
                CommandType = request.CommandType,
                Parameters = request.Parameters,
                CreatedAt = DateTime.UtcNow
            });
        }
        
        return Ok(new { success = true, message = "Command queued" });
    }
    
    /// <summary>
    /// List all registered remote adapters (admin only, requires JWT).
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public IActionResult ListAdapters()
    {
        lock (_lock)
        {
            var adapters = _registeredAdapters.Values.Select(a => new
            {
                a.DeviceId,
                a.DeviceName,
                a.AdapterType,
                a.FirmwareVersion,
                a.IsOnline,
                a.LastHeartbeat,
                a.Capabilities
            }).ToList();
            
            return Ok(new { success = true, adapters });
        }
    }
    
    /// <summary>
    /// Revoke API key for a device (admin only).
    /// </summary>
    [HttpPost("revoke-key")]
    [Authorize(Roles = "Admin")]
    public IActionResult RevokeApiKey([FromBody] RevokeKeyRequest request)
    {
        lock (_lock)
        {
            if (_apiKeys.Remove(request.DeviceId))
            {
                _registeredAdapters.Remove(request.DeviceId);
                _pendingCommands.Remove(request.DeviceId);
                
                _logger.LogInformation("API key revoked for device {DeviceId}", request.DeviceId);
                return Ok(new { success = true, message = "API key revoked" });
            }
        }
        
        return NotFound(new { success = false, message = "Device not found" });
    }
    
    // Private helper methods
    
    private bool ValidateApiKey(string deviceId, string apiKey)
    {
        if (string.IsNullOrEmpty(deviceId) || string.IsNullOrEmpty(apiKey))
        {
            return false;
        }
        
        // First check in-memory store (for newly generated keys)
        lock (_lock)
        {
            if (_apiKeys.TryGetValue(deviceId, out var storedKey))
            {
                if (string.Equals(storedKey, apiKey, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }
        
        // Fallback: validate against deterministic key generation
        // This ensures API keys survive server restarts
        var deterministicKey = GenerateSecureApiKey(deviceId);
        return string.Equals(deterministicKey, apiKey, StringComparison.Ordinal);
    }
    
    private string GenerateSecureApiKey(string deviceId)
    {
        // Create a deterministic API key based on device ID and a secret
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes("ETOP-Remote-Adapter-Secret-2024"));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(deviceId));
        var key = Convert.ToBase64String(hash).Replace("+", "-").Replace("/", "_").Substring(0, 32);
        return API_KEY_PREFIX + key;
    }
}

// Request/Response models

public class GenerateKeyRequest
{
    public string DeviceId { get; set; } = "";
}

public class RevokeKeyRequest
{
    public string DeviceId { get; set; } = "";
}

public class RegisterAdapterRequest
{
    public string DeviceId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string AdapterType { get; set; } = "";
    public string FirmwareVersion { get; set; } = "";
    public string[] Capabilities { get; set; } = Array.Empty<string>();
}

public class HeartbeatRequest
{
    public string DeviceId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public long Timestamp { get; set; }
}

public class CommandResponseRequest
{
    public string CommandId { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public bool Success { get; set; }
    public string Output { get; set; } = "";
    public long DurationMs { get; set; }
}

public class TelemetryPushRequest
{
    public string ApiKey { get; set; } = "";
    public string StreamName { get; set; } = "";
    public string MetricName { get; set; } = "";
    public double Value { get; set; }
    public string Unit { get; set; } = "";
    public string Timestamp { get; set; } = "";
}

public class TelemetryBatchPushRequest
{
    public string ApiKey { get; set; } = "";
    public List<TelemetryPushRequest>? Telemetry { get; set; }
}

public class QueueCommandRequest
{
    public string CommandType { get; set; } = "";
    public string Parameters { get; set; } = "";
}

// Internal models

public class RemoteAdapterInfo
{
    public string DeviceId { get; set; } = "";
    public string DeviceName { get; set; } = "";
    public string AdapterType { get; set; } = "";
    public string FirmwareVersion { get; set; } = "";
    public string[] Capabilities { get; set; } = Array.Empty<string>();
    public DateTime LastHeartbeat { get; set; }
    public bool IsOnline { get; set; }
}

public class PendingCommand
{
    public string Id { get; set; } = "";
    public string CommandType { get; set; } = "";
    public string Parameters { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}
