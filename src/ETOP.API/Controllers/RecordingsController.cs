using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Recordings.Entities;
using ETOP.Infrastructure.Recordings;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RecordingsController : ControllerBase
{
    private readonly IApplicationDbContext _context;
    private readonly ICurrentUserService _currentUser;
    private readonly IWebHostEnvironment _env;
    private readonly IRecordingSyncService _syncService;
    private readonly ICallRecordingService _recordingService;
    private readonly AsteriskCallConfig _config;

    public RecordingsController(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IWebHostEnvironment env,
        IRecordingSyncService syncService,
        ICallRecordingService recordingService,
        IOptions<AsteriskCallConfig> config)
    {
        _context = context;
        _currentUser = currentUser;
        _env = env;
        _syncService = syncService;
        _recordingService = recordingService;
        _config = config.Value;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException();

    [HttpGet("device/{deviceId}")]
    public async Task<IActionResult> GetByDevice(Guid deviceId)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        // Auto-finalize any orphaned recordings (stuck in "Recording" status)
        _ = _recordingService.FinalizeOrphanedRecordingsAsync();

        var query = _context.Set<CallRecording>().Where(r => r.DeviceId == deviceId);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);

        var recordings = await query
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync();

        var result = new List<object>();
        if (!recordings.Any()) return Ok(result);

        var minTime = recordings.Min(r => r.StartedAt);
        var maxTime = recordings.Max(r => r.EndedAt ?? DateTime.UtcNow);

        var berData = await _context.Set<ETOP.Domain.Devices.Entities.TelemetryStream>()
            .Where(t => t.DeviceId == deviceId && t.MetricName == "ber" && t.Timestamp >= minTime && t.Timestamp <= maxTime)
            .Select(t => new { t.Timestamp, t.Value })
            .ToListAsync();

        foreach (var r in recordings)
        {
            var endTime = r.EndedAt ?? DateTime.UtcNow;
            var maxBer = berData
                .Where(t => t.Timestamp >= r.StartedAt && t.Timestamp <= endTime)
                .Select(t => (double?)t.Value)
                .Max();

            result.Add(new
            {
                id = r.Id,
                deviceId = r.DeviceId,
                phoneNumber = r.PhoneNumber,
                direction = r.Direction,
                startedAt = r.StartedAt,
                endedAt = r.EndedAt,
                durationSeconds = r.DurationSeconds,
                status = r.Status,
                asteriskChannel = r.AsteriskChannel,
                fileSizeBytes = r.FileSizeBytes,
                maxBer = maxBer,
                callerInfo = r.CallerInfo
            });
        }

        return Ok(result);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        var query = _context.Set<CallRecording>().Where(r => r.Id == id);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);
            
        var recording = await query.FirstOrDefaultAsync();
        if (recording == null) return NotFound();
        return Ok(recording);
    }

    [HttpGet("{id}/audio/{token?}")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAudio(Guid id, string? token = null)
    {
        // Validate token from query string (for <audio> tag which can't set headers)
        if (!string.IsNullOrEmpty(token))
        {
            var validated = await ValidateTokenFromQueryAsync(token);
            if (!validated)
                return Unauthorized(new { error = "Invalid or expired token" });
        }
        else
        {
            // Fall back to standard auth (header/cookie)
            var authResult = await HttpContext.AuthenticateAsync();
            if (!authResult.Succeeded)
                return Unauthorized();
        }

        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        var query = _context.Set<CallRecording>().Where(r => r.Id == id);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);

        var recording = await query.FirstOrDefaultAsync();
        if (recording == null) return NotFound();
        if (string.IsNullOrEmpty(recording.RecordingPath)) return NotFound();

        var fileName = Path.GetFileName(recording.RecordingPath);
        if (string.IsNullOrEmpty(fileName)) return NotFound();

        var recordingsDir = _config.LocalRecordingPath;
        var filePath = Path.Combine(recordingsDir, fileName);

        // Path traversal validation: ensure the resolved path is within the recordings directory
        var fullRecordingsDir = Path.GetFullPath(recordingsDir);
        var fullFilePath = Path.GetFullPath(filePath);
        if (!fullFilePath.StartsWith(fullRecordingsDir, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid recording path" });
        }

        if (!System.IO.File.Exists(filePath))
        {
            try
            {
                var synced = await _syncService.SyncRecordingAsync(fileName);
                if (!synced || !System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Recording file not found on local or remote server", path = recording.RecordingPath });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to sync recording from remote", details = ex.Message });
            }
        }

        if (recording.FileSizeBytes == 0)
        {
            try
            {
                recording.FileSizeBytes = new System.IO.FileInfo(filePath).Length;
                await _context.SaveChangesAsync();
            }
            catch { /* Ignore */ }
        }

        return PhysicalFile(filePath, "audio/wav", enableRangeProcessing: true);
    }

    private Task<bool> ValidateTokenFromQueryAsync(string token)
    {
        try
        {
            var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
            var configuration = HttpContext.RequestServices.GetService<IConfiguration>();
            if (configuration == null) return Task.FromResult(false);

            var jwtKey = configuration["Jwt:Key"];
            if (string.IsNullOrEmpty(jwtKey)) return Task.FromResult(false);

            var validationParams = new Microsoft.IdentityModel.Tokens.TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = configuration["Jwt:Issuer"],
                ValidAudience = configuration["Jwt:Audience"],
                IssuerSigningKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(
                    System.Text.Encoding.UTF8.GetBytes(jwtKey))
            };

            var principal = handler.ValidateToken(token, validationParams, out _);
            if (principal?.Identity?.IsAuthenticated == true)
            {
                HttpContext.User = principal;
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }
        catch
        {
            return Task.FromResult(false);
        }
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        var query = _context.Set<CallRecording>().Where(r => r.Id == id);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);
            
        var recording = await query.FirstOrDefaultAsync();
        if (recording == null) return NotFound();
        if (string.IsNullOrEmpty(recording.RecordingPath)) return NotFound();

        var filePath = Path.Combine(_config.LocalRecordingPath, recording.RecordingPath);

        // Path traversal validation
        var fullRecordingsDir2 = Path.GetFullPath(_config.LocalRecordingPath);
        var fullFilePath2 = Path.GetFullPath(filePath);
        if (!fullFilePath2.StartsWith(fullRecordingsDir2, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Invalid recording path" });
        }

        if (!System.IO.File.Exists(filePath))
        {
            try
            {
                var synced = await _syncService.SyncRecordingAsync(recording.RecordingPath);
                if (!synced || !System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Recording file not found on local or remote server" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to sync recording from remote", details = ex.Message });
            }
        }

        if (recording.FileSizeBytes == 0)
        {
            try
            {
                recording.FileSizeBytes = new System.IO.FileInfo(filePath).Length;
                await _context.SaveChangesAsync();
            }
            catch { /* Ignore */ }
        }

        var contentType = recording.Format?.ToLower() == "mp3" ? "audio/mpeg" : "audio/wav";

        // Generate descriptive filename in local time (Peru UTC-5)
        var peruTz = TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
        var localTime = TimeZoneInfo.ConvertTimeFromUtc(recording.StartedAt, peruTz);
        var phone = recording.PhoneNumber?.Replace("+", "").Replace(" ", "").Replace("-", "") ?? "unknown";
        var date = localTime.ToString("yyyy-MM-dd_HHmmss");
        var ext = recording.Format?.ToLower() == "mp3" ? "mp3" : "wav";
        var downloadName = $"etop_{phone}_{date}.{ext}";

        return PhysicalFile(filePath, contentType, downloadName, enableRangeProcessing: true);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        var query = _context.Set<CallRecording>().Where(r => r.Id == id);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);
            
        var recording = await query.FirstOrDefaultAsync();
        if (recording == null) return NotFound();

        // Delete file if exists
        if (!string.IsNullOrEmpty(recording.RecordingPath))
        {
            var filePath = Path.Combine(_config.LocalRecordingPath, recording.RecordingPath);
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
                
            // Attempt to delete from remote
            _ = _syncService.DeleteRemoteRecordingAsync(recording.RecordingPath);
        }

        _context.Set<CallRecording>().Remove(recording);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("stats/{deviceId}")]
    public async Task<IActionResult> GetStats(Guid deviceId)
    {
        Guid? tenantId = User.IsInRole("Admin") || User.HasClaim("permission", "platform:admin") ? null : GetTenantId();
        
        var query = _context.Set<CallRecording>().Where(r => r.DeviceId == deviceId);
        if (tenantId.HasValue)
            query = query.Where(r => r.TenantId == tenantId.Value);
            
        var recordings = await query.ToListAsync();

        return Ok(new
        {
            totalRecordings = recordings.Count,
            completedRecordings = recordings.Count(r => r.Status == "Completed"),
            totalDurationSeconds = recordings.Where(r => r.DurationSeconds.HasValue).Sum(r => r.DurationSeconds!.Value),
            totalSizeBytes = recordings.Sum(r => r.FileSizeBytes),
            lastRecordingAt = recordings.OrderByDescending(r => r.StartedAt).FirstOrDefault()?.StartedAt
        });
    }
}
