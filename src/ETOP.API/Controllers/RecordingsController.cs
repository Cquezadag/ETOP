using ETOP.Application.Common.Interfaces;
using ETOP.Domain.Recordings.Entities;
using ETOP.Infrastructure.Recordings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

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

    public RecordingsController(
        IApplicationDbContext context,
        ICurrentUserService currentUser,
        IWebHostEnvironment env,
        IRecordingSyncService syncService)
    {
        _context = context;
        _currentUser = currentUser;
        _env = env;
        _syncService = syncService;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException();

    [HttpGet("device/{deviceId}")]
    public async Task<IActionResult> GetByDevice(Guid deviceId)
    {
        var recordings = await _context.Set<CallRecording>()
            .Where(r => r.TenantId == GetTenantId() && r.DeviceId == deviceId)
            .OrderByDescending(r => r.StartedAt)
            .ToListAsync();
        return Ok(recordings);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        var recording = await _context.Set<CallRecording>()
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == GetTenantId());
        if (recording == null) return NotFound();
        return Ok(recording);
    }

    [HttpGet("{id}/audio")]
    public async Task<IActionResult> GetAudio(Guid id)
    {
        var recording = await _context.Set<CallRecording>()
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == GetTenantId());
        if (recording == null) return NotFound();
        if (string.IsNullOrEmpty(recording.RecordingPath)) return NotFound();

        var recordingsDir = Path.Combine(_env.ContentRootPath, "recordings");
        var filePath = Path.Combine(recordingsDir, recording.RecordingPath);

        if (!System.IO.File.Exists(filePath))
        {
            try
            {
                var synced = await _syncService.SyncRecordingAsync(recording.RecordingPath);
                if (!synced || !System.IO.File.Exists(filePath))
                    return NotFound(new { error = "Recording file not found on local or remote server", path = recording.RecordingPath });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = "Failed to sync recording from remote", details = ex.Message });
            }
        }

        var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
        return File(fileBytes, "audio/wav", $"{recording.Id}.wav");
    }

    [HttpGet("{id}/download")]
    public async Task<IActionResult> Download(Guid id)
    {
        var recording = await _context.Set<CallRecording>()
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == GetTenantId());
        if (recording == null) return NotFound();
        if (string.IsNullOrEmpty(recording.RecordingPath)) return NotFound();

        var recordingsDir = Path.Combine(_env.ContentRootPath, "recordings");
        var filePath = Path.Combine(recordingsDir, recording.RecordingPath);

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

        var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
        var fileName = $"{recording.PhoneNumber}_{recording.StartedAt:yyyyMMdd_HHmmss}.{recording.Format}";
        return File(fileBytes, "application/octet-stream", fileName);
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        var recording = await _context.Set<CallRecording>()
            .FirstOrDefaultAsync(r => r.Id == id && r.TenantId == GetTenantId());
        if (recording == null) return NotFound();

        // Delete file if exists
        if (!string.IsNullOrEmpty(recording.RecordingPath))
        {
            var recordingsDir = Path.Combine(_env.ContentRootPath, "recordings");
            var filePath = Path.Combine(recordingsDir, recording.RecordingPath);
            if (System.IO.File.Exists(filePath))
                System.IO.File.Delete(filePath);
        }

        _context.Set<CallRecording>().Remove(recording);
        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpGet("stats/{deviceId}")]
    public async Task<IActionResult> GetStats(Guid deviceId)
    {
        var recordings = await _context.Set<CallRecording>()
            .Where(r => r.TenantId == GetTenantId() && r.DeviceId == deviceId)
            .ToListAsync();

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
