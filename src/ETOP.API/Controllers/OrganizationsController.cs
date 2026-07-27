using ETOP.Application.Organizations.Commands.CreateOrganization;
using ETOP.Application.Organizations.Commands.SuspendOrganization;
using ETOP.Application.Organizations.Commands.UpdateOrganization;
using ETOP.Application.Organizations.Queries.GetOrganizationById;
using ETOP.Application.Organizations.Queries.GetOrganizations;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrganizationsController : ControllerBase
{
    private readonly ISender _sender;

    public OrganizationsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// List all organizations with pagination and search.
    /// </summary>
    /// <param name="query">Pagination and search parameters</param>
    /// <returns>List of organizations</returns>
    [HttpGet]
    public async Task<IActionResult> GetOrganizations([FromQuery] GetOrganizationsQuery query)
    {
        var result = await _sender.Send(query);
        return Ok(result);
    }

    /// <summary>
    /// Get organization by ID with tenants.
    /// </summary>
    /// <param name="id">Organization ID</param>
    /// <returns>Organization details</returns>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetOrganizationById(Guid id)
    {
        var result = await _sender.Send(new GetOrganizationByIdQuery { Id = id });
        return Ok(result);
    }

    /// <summary>
    /// Create a new organization. Requires Admin role.
    /// </summary>
    /// <param name="command">Organization details</param>
    /// <returns>Created organization ID</returns>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CreateOrganization([FromBody] CreateOrganizationCommand command)
    {
        var organizationId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetOrganizationById), new { id = organizationId }, new { id = organizationId });
    }

    /// <summary>
    /// Update organization name and plan. Requires Admin role.
    /// </summary>
    /// <param name="id">Organization ID</param>
    /// <param name="request">Update details</param>
    /// <returns>No content</returns>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateOrganization(Guid id, [FromBody] UpdateOrganizationRequest request)
    {
        var command = new UpdateOrganizationCommand
        {
            Id = id,
            Name = request.Name,
            Plan = request.Plan
        };
        await _sender.Send(command);
        return NoContent();
    }

    /// <summary>
    /// Suspend an organization. Requires Admin role.
    /// </summary>
    /// <param name="id">Organization ID</param>
    /// <returns>No content</returns>
    [HttpPut("{id:guid}/suspend")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SuspendOrganization(Guid id)
    {
        await _sender.Send(new SuspendOrganizationCommand { Id = id });
        return NoContent();
    }
}
