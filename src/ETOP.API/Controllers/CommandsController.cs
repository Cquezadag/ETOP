using ETOP.Application.Common.Interfaces;
using ETOP.Application.Devices.Commands.SendCommand;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ETOP.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class CommandsController : ControllerBase
{
    private readonly ISender _sender;
    private readonly ICurrentUserService _currentUser;

    public CommandsController(ISender sender, ICurrentUserService currentUser)
    {
        _sender = sender;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Send a command to a device.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> SendCommand([FromBody] SendCommandCommand command)
    {
        command.CallerInfo = _currentUser.Email;
        var result = await _sender.Send(command);
        return Ok(result);
    }
}
