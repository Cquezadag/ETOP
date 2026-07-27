using ETOP.Application.AlertRules;
using ETOP.Application.Common.Interfaces;
using ETOP.Domain.AlertRules.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class RulesController : ControllerBase
{
    private readonly IAlertRuleService _ruleService;
    private readonly ICurrentUserService _currentUser;

    public RulesController(IAlertRuleService ruleService, ICurrentUserService currentUser)
    {
        _ruleService = ruleService;
        _currentUser = currentUser;
    }

    private Guid GetTenantId() => _currentUser.TenantId ?? throw new UnauthorizedAccessException("Tenant not found in token");

    [HttpGet]
    public async Task<IActionResult> GetRules([FromQuery] bool includeDefaults = true, CancellationToken cancellationToken = default)
    {
        var rules = await _ruleService.GetRulesAsync(GetTenantId(), includeDefaults, cancellationToken);
        return Ok(rules);
    }

    [HttpGet("defaults")]
    public async Task<IActionResult> GetDefaultRules(CancellationToken cancellationToken = default)
    {
        var rules = await _ruleService.GetDefaultRulesAsync(cancellationToken);
        return Ok(rules);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetRule(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleService.GetRuleByIdAsync(id, cancellationToken);
        if (rule == null) return NotFound();
        if (!rule.IsDefault && rule.TenantId != GetTenantId()) return Forbid();
        return Ok(rule);
    }

    [HttpGet("effective/{ruleId}")]
    public async Task<IActionResult> GetEffectiveRule(string ruleId, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleService.GetEffectiveRuleAsync(GetTenantId(), ruleId, cancellationToken);
        if (rule == null) return NotFound();
        return Ok(rule);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> CreateRule([FromBody] CreateRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = AlertRule.CreateTenantOverride(
            GetTenantId(),
            request.RuleId,
            request.Name,
            request.Description,
            request.StreamName,
            request.MetricName,
            request.Operator,
            request.Threshold,
            request.Severity,
            request.DeviceType,
            request.Duration);

        var created = await _ruleService.CreateRuleAsync(rule, cancellationToken);
        return CreatedAtAction(nameof(GetRule), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] UpdateRuleRequest request, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleService.GetRuleByIdAsync(id, cancellationToken);
        if (rule == null) return NotFound();
        if (!rule.IsDefault && rule.TenantId != GetTenantId()) return Forbid();

        if (request.Name != null) rule.UpdateName(request.Name);
        if (request.Description != null) rule.UpdateDescription(request.Description);
        if (request.Threshold.HasValue) rule.UpdateThreshold(request.Threshold.Value);
        if (request.Severity != null) rule.UpdateSeverity(request.Severity);
        if (request.Operator != null && request.Threshold.HasValue)
            rule.UpdateOperator(request.Operator, request.Threshold.Value);

        if (request.IsActive == true) rule.Activate();
        else if (request.IsActive == false) rule.Deactivate();

        await _ruleService.UpdateRuleAsync(rule, cancellationToken);
        return Ok(rule);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> DeleteRule(Guid id, CancellationToken cancellationToken = default)
    {
        var rule = await _ruleService.GetRuleByIdAsync(id, cancellationToken);
        if (rule == null) return NotFound();
        if (!rule.IsDefault && rule.TenantId != GetTenantId()) return Forbid();

        await _ruleService.DeleteRuleAsync(id, cancellationToken);
        return NoContent();
    }
}

public class CreateRuleRequest
{
    public string RuleId { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string StreamName { get; set; } = string.Empty;
    public string MetricName { get; set; } = string.Empty;
    public string Operator { get; set; } = "LessThan";
    public double Threshold { get; set; }
    public string Severity { get; set; } = "Medium";
    public string? DeviceType { get; set; }
    public TimeSpan? Duration { get; set; }
}

public class UpdateRuleRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Operator { get; set; }
    public double? Threshold { get; set; }
    public string? Severity { get; set; }
    public bool? IsActive { get; set; }
}
