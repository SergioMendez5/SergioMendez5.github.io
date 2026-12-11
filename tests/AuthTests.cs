using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.DTOs;
using PortfolioApi.Entities;

namespace PortfolioApi.Tests;

public class AuthTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;
    private readonly TestWebAppFactory _factory;

    public AuthTests(TestWebAppFactory factory)
    {
        _factory = factory;
        _client = factory.MaakClientMetCookies();
    }

    [Fact]
    public async Task Register_MetGeldigeGegevens_Geeft200()
    {
        // Arrange
        var dto = new RegisterDto("nieuw@test.nl", "Wachtwoord1");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var scope = _factory.Services.CreateScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var gebruiker = await users.FindByEmailAsync(dto.Email);
        Assert.NotNull(gebruiker);
        Assert.Equal(new[] { "Gast" }, await users.GetRolesAsync(gebruiker));
    }

    [Fact]
    public async Task Register_MetTeKortWachtwoord_Geeft400()
    {
        // Arrange
        var dto = new RegisterDto("kort@test.nl", "123");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Login_MetOnbekendeGebruiker_Geeft401()
    {
        // Arrange
        var dto = new LoginDto("onbekend@test.nl", "Wachtwoord1");

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_NaRegistratie_Geeft200()
    {
        // Arrange
        var email = "logintest@test.nl";
        var registratie = await _client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));
        Assert.Equal(HttpStatusCode.OK, registratie.StatusCode);

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, "Wachtwoord1"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains(response.Headers.GetValues("Set-Cookie"), cookie =>
            cookie.StartsWith(".AspNetCore.Identity.Application=", StringComparison.Ordinal) &&
            cookie.Contains("httponly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task HuidigeGebruiker_VolgtAanmeldsessie()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/auth/me")).StatusCode);

        var email = "sessie@test.nl";
        var registration = await _client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));
        registration.EnsureSuccessStatusCode();
        var login = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, "Wachtwoord1"));
        login.EnsureSuccessStatusCode();

        var user = await _client.GetFromJsonAsync<CurrentUserDto>("/api/auth/me");
        Assert.NotNull(user);
        Assert.Equal(email, user.Email);
        Assert.Equal(new[] { "Gast" }, user.Roles);

        var logout = await _client.PostAsync("/api/auth/logout", null);
        logout.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Unauthorized, (await _client.GetAsync("/api/auth/me")).StatusCode);
    }
}
