using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace SMM.Api.Controllers;

[ApiController]
[Route("api/antiforgery")]
[AllowAnonymous]
public class AntiforgeryController(IAntiforgery antiforgery) : ControllerBase
{
    public const string CookieName = "XSRF-TOKEN";

    [HttpGet("token")]
    [IgnoreAntiforgeryToken]
    public IActionResult GetToken()
    {
        var tokens = antiforgery.GetAndStoreTokens(HttpContext);

        Response.Cookies.Append(CookieName, tokens.RequestToken!, new CookieOptions
        {
            HttpOnly = false,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
        });

        return NoContent();
    }
}
