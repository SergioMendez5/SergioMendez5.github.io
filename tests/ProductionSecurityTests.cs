using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using PortfolioApi.DTOs;

namespace PortfolioApi.Tests;

public class ProductionSecurityTests
{
    [Fact]
    public async Task Productiesessie_VereistCsrfEnBeveiligtCookie()
    {
        using var factory = new ProductionFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = true
        });
        var account = new RegisterDto("csrf@test.nl", "Wachtwoord1");

        using var rejected = await client.PostAsJsonAsync("/api/auth/register", account);
        Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);

        using var csrf = await client.GetAsync("/api/auth/csrf");
        csrf.EnsureSuccessStatusCode();
        var body = await csrf.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", body.GetProperty("requestToken").GetString());

        using var registration = await client.PostAsJsonAsync("/api/auth/register", account);
        registration.EnsureSuccessStatusCode();
        using var login = await client.PostAsJsonAsync("/api/auth/login", new LoginDto(account.Email, account.Wachtwoord));
        login.EnsureSuccessStatusCode();
        Assert.Contains(login.Headers.GetValues("Set-Cookie"), cookie =>
            cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal) &&
            cookie.Contains("; secure", StringComparison.OrdinalIgnoreCase) &&
            cookie.Contains("; httponly", StringComparison.OrdinalIgnoreCase));

        using var oldToken = await client.PostAsync("/api/auth/logout", null);
        Assert.Equal(HttpStatusCode.BadRequest, oldToken.StatusCode);

        var authenticatedToken = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        client.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", authenticatedToken.GetProperty("requestToken").GetString());
        using var logout = await client.PostAsync("/api/auth/logout", null);
        logout.EnsureSuccessStatusCode();
        using var me = await client.GetAsync("/api/auth/me");
        Assert.Equal(HttpStatusCode.Unauthorized, me.StatusCode);
    }

    private sealed class ProductionFactory : TestWebAppFactory
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            base.ConfigureWebHost(builder);
            builder.UseEnvironment("Production");
        }
    }
}
