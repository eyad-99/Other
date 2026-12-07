
using AuthService.Models;
using AuthService.Protos;
using Grpc.Core;
using Microsoft.AspNetCore.Identity;

namespace AuthService.Services;

public class UserGrpcService : UserGrpc.UserGrpcBase
{
    private readonly UserManager<ApplicationUser> _userManager;

    public UserGrpcService(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    public override async Task<UserResponse> GetUser(
       UserRequest request,
       ServerCallContext context)
    {
        var user = await _userManager.FindByIdAsync(request.UserId);

        if (user == null)
        {
            throw new RpcException(
                new Status(StatusCode.NotFound, "User not found"));
        }

        return new UserResponse
        {
            UserId = user.Id,
            Email = user.Email ?? ""
        };
    }
}
