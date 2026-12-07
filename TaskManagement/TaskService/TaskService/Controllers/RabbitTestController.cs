
using Microsoft.AspNetCore.Mvc;
using RabbitMQ.Client;

namespace TaskService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class RabbitTestController : ControllerBase
{
    [HttpGet("connect")]
    public async Task<IActionResult> Connect()
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            Port = 5672,
            UserName = "guest",
            Password = "guest"
        };

        await using var connection =
            await factory.CreateConnectionAsync();

        return Ok("Connected to RabbitMQ successfully!");
    }
}
