using ETOP.Application.IAM.Commands.ActivateUser;
using ETOP.Application.IAM.Commands.ChangePassword;
using ETOP.Application.IAM.Commands.CreateUser;
using ETOP.Application.IAM.Commands.DeactivateUser;
using ETOP.Application.IAM.Commands.UpdateUserRole;
using ETOP.Application.IAM.Queries.GetAllRoles;
using ETOP.Application.IAM.Queries.GetUserById;
using ETOP.Application.IAM.Queries.GetUsers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ISender _sender;

    public UsersController(ISender sender)
    {
        _sender = sender;
    }

    [HttpGet]
    [Authorize(Policy = "permission:user:read")]
    public async Task<IActionResult> GetUsers([FromQuery] GetUsersQuery query)
    {
        var result = await _sender.Send(query);
        Response.Headers.Append("X-Total-Count", result.TotalCount.ToString());
        Response.Headers.Append("X-Total-Pages", result.TotalPages.ToString());
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "permission:user:read")]
    public async Task<IActionResult> GetUserById(Guid id)
    {
        var result = await _sender.Send(new GetUserByIdQuery { UserId = id });
        if (result is null)
            return NotFound(new { error = new { message = "User not found." } });
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Policy = "permission:user:create")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserCommand command)
    {
        var userId = await _sender.Send(command);
        return CreatedAtAction(nameof(GetUserById), new { id = userId }, new { id = userId });
    }

    [HttpPut("{id:guid}/roles")]
    [Authorize(Policy = "permission:user:update")]
    public async Task<IActionResult> UpdateUserRoles(Guid id, [FromBody] UpdateUserRoleCommand command)
    {
        command.UserId = id;
        await _sender.Send(command);
        return NoContent();
    }

    [HttpPut("{id:guid}/activate")]
    [Authorize(Policy = "permission:user:update")]
    public async Task<IActionResult> ActivateUser(Guid id)
    {
        await _sender.Send(new ActivateUserCommand { UserId = id });
        return NoContent();
    }

    [HttpPut("{id:guid}/deactivate")]
    [Authorize(Policy = "permission:user:delete")]
    public async Task<IActionResult> DeactivateUser(Guid id)
    {
        await _sender.Send(new DeactivateUserCommand { UserId = id });
        return NoContent();
    }

    [HttpPut("{id:guid}/password")]
    [Authorize(Policy = "permission:user:update")]
    public async Task<IActionResult> ChangePassword(Guid id, [FromBody] ChangePasswordCommand command)
    {
        command.UserId = id;
        await _sender.Send(command);
        return NoContent();
    }

    [HttpGet("roles")]
    [Authorize(Policy = "permission:role:read")]
    public async Task<IActionResult> GetAllRoles()
    {
        var result = await _sender.Send(new GetAllRolesQuery());
        return Ok(result);
    }

    [HttpPut("preferences")]
    public async Task<IActionResult> UpdatePreferences([FromBody] ETOP.Application.IAM.Commands.UpdateUserPreferences.UpdateUserPreferencesCommand command)
    {
        var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdString) || !Guid.TryParse(userIdString, out var userId))
            return Unauthorized();

        command.UserId = userId;
        await _sender.Send(command);
        return NoContent();
    }
}
