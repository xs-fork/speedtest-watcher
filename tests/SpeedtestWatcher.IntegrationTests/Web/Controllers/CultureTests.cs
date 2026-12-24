using System.Net;
using Microsoft.AspNetCore.Localization;
using SpeedtestWatcher.IntegrationTests.Fixtures;

namespace SpeedtestWatcher.IntegrationTests.Web.Controllers;

public sealed class CultureTests : IClassFixture<SignInOffApp>
{
    private readonly SignInOffApp _app;

    public CultureTests(SignInOffApp app)
    {
        _app = app;
    }

    [Fact]
    public async Task SettingCulturePersistsTheCookieAndRedirectsLocally()
    {
        using var client = _app.CreateClientWithoutRedirects();
        using var response = await client.GetAsync("/culture/set?culture=zh-CN&redirectUri=/settings/display", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/settings/display", response.Headers.Location?.ToString());

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), header => header.StartsWith(CookieRequestCultureProvider.DefaultCookieName + "=", StringComparison.Ordinal));
        Assert.Contains("zh-CN", cookie, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ExternalRedirectUriFallsBackToHome()
    {
        using var client = _app.CreateClientWithoutRedirects();
        using var response = await client.GetAsync("/culture/set?culture=en&redirectUri=https://evil.example", TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("/", response.Headers.Location?.ToString());
    }
}
