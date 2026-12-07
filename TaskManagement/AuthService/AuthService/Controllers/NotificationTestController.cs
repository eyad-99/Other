
using AuthService.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace AuthService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class NotificationTestController : ControllerBase
{
    private readonly IHubContext<NotificationHub> _hub;

    public NotificationTestController(
        IHubContext<NotificationHub> hub)
    {
        _hub = hub;
    }

    [HttpPost]
    public async Task<IActionResult> Send()
    {
        await _hub.Clients.All.SendAsync(
            "ReceiveNotification",
            "Hello from AuthService!");

        return Ok("Notification sent!");
    }
}
