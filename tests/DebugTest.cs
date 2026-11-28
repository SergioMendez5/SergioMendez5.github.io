using System.Net;
using System.Net.Http.Json;
using PortfolioApi.DTOs;

namespace PortfolioApi.Tests;

public class DebugTest : IClassFixture<TestWebAppFactory>
{
    private readonly HttpClient _client;

    public DebugTest(TestWebAppFactory factory)
    {
        factory.InitialiseRollenAsync().GetAwaiter().GetResult();
        _client = factory.MaakClientMetCookies();
    }

    [Fact]
    public async Task Register_ToonResponseBody()
    {
        var dto = new RegisterDto("debug@test.nl", "Wachtwoord1");
        var response = await _client.PostAsJsonAsync("/api/auth/register", dto);
        var body = await response.Content.ReadAsStringAsync();
        // Dit toont de body in de test output
        Assert.True(response.IsSuccessStatusCode, $"Status: {response.StatusCode}, Body: {body}");
    }
}
