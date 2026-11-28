using System.Net;
using System.Net.Http.Json;
using PortfolioApi.DTOs;

namespace PortfolioApi.Tests;

public class AuthTests : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public AuthTests(TestWebAppFactory factory)
    {
        factory.InitialiseRollenAsync().GetAwaiter().GetResult();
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
        await _client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));

        // Act
        var response = await _client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, "Wachtwoord1"));

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
