using ETOP.Application.Common.Interfaces;
using ETOP.Application.NotificationPreferences;
using ETOP.Domain.NotificationPreferences.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/notification-preferences")]
public class NotificationPreferencesController : ControllerBase
{
    private readonly INotificationPreferenceService _preferenceService;
    private readonly ICurrentUserService _currentUser;

    public NotificationPreferencesController(INotificationPreferenceService preferenceService, ICurrentUserService currentUser)
    {
        _preferenceService = preferenceService;
        _currentUser = currentUser;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet]
    public async Task<IActionResult> GetPreferences(CancellationToken cancellationToken = default)
    {
        var preferences = await _preferenceService.GetPreferencesAsync(GetTenantId(), cancellationToken);
        return Ok(preferences);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetPreference(Guid id, CancellationToken cancellationToken = default)
    {
        var preference = await _preferenceService.GetPreferenceByIdAsync(id, cancellationToken);
        if (preference == null) return NotFound();
        if (preference.TenantId != GetTenantId()) return Forbid();
        return Ok(preference);
    }

    [HttpGet("rule/{ruleId}")]
    public async Task<IActionResult> GetPreferencesForRule(string ruleId, CancellationToken cancellationToken = default)
    {
        var preferences = await _preferenceService.GetPreferencesForRuleAsync(GetTenantId(), ruleId, cancellationToken);
        return Ok(preferences);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> CreatePreference([FromBody] CreatePreferenceRequest request, CancellationToken cancellationToken = default)
    {
        var preference = new NotificationPreference(
            GetTenantId(),
            request.Channel,
            request.Recipient,
            request.RuleId,
            request.SeverityFilter);

        var created = await _preferenceService.CreatePreferenceAsync(preference, cancellationToken);
        return CreatedAtAction(nameof(GetPreference), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> UpdatePreference(Guid id, [FromBody] UpdatePreferenceRequest request, CancellationToken cancellationToken = default)
    {
        var preference = await _preferenceService.GetPreferenceByIdAsync(id, cancellationToken);
        if (preference == null) return NotFound();
        if (preference.TenantId != GetTenantId()) return Forbid();

        if (request.Channel != null) preference.UpdateChannel(request.Channel);
        if (request.Recipient != null) preference.UpdateRecipient(request.Recipient);
        if (request.SeverityFilter != null) preference.UpdateSeverityFilter(request.SeverityFilter);
        if (request.RuleId != null) preference.UpdateRule(request.RuleId);

        if (request.IsEnabled == true) preference.Enable();
        else if (request.IsEnabled == false) preference.Disable();

        await _preferenceService.UpdatePreferenceAsync(preference, cancellationToken);
        return Ok(preference);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeletePreference(Guid id, CancellationToken cancellationToken = default)
    {
        var preference = await _preferenceService.GetPreferenceByIdAsync(id, cancellationToken);
        if (preference == null) return NotFound();
        if (preference.TenantId != GetTenantId()) return Forbid();

        await _preferenceService.DeletePreferenceAsync(id, cancellationToken);
        return NoContent();
    }
}

public class CreatePreferenceRequest
{
    public string Channel { get; set; } = string.Empty;
    public string Recipient { get; set; } = string.Empty;
    public string? RuleId { get; set; }
    public string? SeverityFilter { get; set; }
}

public class UpdatePreferenceRequest
{
    public string? Channel { get; set; }
    public string? Recipient { get; set; }
    public string? RuleId { get; set; }
    public string? SeverityFilter { get; set; }
    public bool? IsEnabled { get; set; }
}
