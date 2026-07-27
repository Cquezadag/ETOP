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

    public CommandsController(ISender sender)
    {
        _sender = sender;
    }

    /// <summary>
    /// Send a command to a device.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "Admin,Operator")]
    public async Task<IActionResult> SendCommand([FromBody] SendCommandCommand command)
    {
        var result = await _sender.Send(command);
        return Ok(result);
    }
}
