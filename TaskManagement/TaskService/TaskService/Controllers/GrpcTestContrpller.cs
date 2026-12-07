
using Microsoft.AspNetCore.Mvc;
using TaskService.Protos;

namespace TaskService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class GrpcTestController : ControllerBase
{
    private readonly UserGrpc.UserGrpcClient _client;

    public GrpcTestController(UserGrpc.UserGrpcClient client)
    {
        _client = client;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        var response = await _client.GetUserAsync(
            new UserRequest { UserId = id });

        return Ok(new
        {
            response.UserId,
            response.Email
        });
    }
}
