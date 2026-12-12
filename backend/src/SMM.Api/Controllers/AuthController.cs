using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using SMM.Api.Infrastructure;
using SMM.Services.Accounts;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IAccountService accountService) : ControllerBase
{
    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<CurrentUserDto>> Register(RegisterRequest request) =>
        await accountService.RegisterAsync(request);

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.Auth)]
    public async Task<ActionResult<CurrentUserDto>> Login(LoginRequest request) =>
        await accountService.LoginAsync(request);

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await accountService.LogoutAsync();
        return NoContent();
    }

    [HttpGet("me")]
    public async Task<ActionResult<CurrentUserDto>> Me() =>
        await accountService.GetCurrentUserAsync(User.GetUserId());
}
