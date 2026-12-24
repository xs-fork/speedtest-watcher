using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using SpeedtestWatcher.Application.Configuration;

namespace SpeedtestWatcher.Web.Controllers;

[ApiController]
[ApiExplorerSettings(IgnoreApi = true)]
public class CultureController : ControllerBase
{
    [HttpGet("/culture/set")]
    [AllowAnonymous]
    public IActionResult Set([FromQuery] string? culture, [FromQuery] string? redirectUri)
    {
        if (SupportedLanguages.TryNormalize(culture, out var normalized))
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(normalized)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    SameSite = SameSiteMode.Lax,
                    Secure = Request.IsHttps,
                    Path = "/"
                });
        }

        return LocalRedirect(Url.IsLocalUrl(redirectUri) ? redirectUri : "/");
    }
}
