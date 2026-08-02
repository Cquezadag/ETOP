using ETOP.Application.IAM.Commands.CreateRole;
using ETOP.Application.IAM.Queries.GetAllRoles;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RolesController : ControllerBase
{
    private readonly ISender _sender;

    public RolesController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Authorize(Policy = "permission:role:read")]
    public async Task<IActionResult> GetRoles()
    {
        var result = await _sender.Send(new GetAllRolesQuery());
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "permission:role:create")]
    public async Task<IActionResult> CreateRole([FromBody] CreateRoleCommand command)
    {
        var roleId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetRoles), new { id = roleId }, new { id = roleId });
    }
}
