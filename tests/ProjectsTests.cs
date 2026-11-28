using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.DTOs;
using PortfolioApi.Entities;

namespace PortfolioApi.Tests;

public class ProjectsTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public ProjectsTests(TestWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient NieuweClient() => _factory.MaakClientMetCookies();

    private async Task<HttpClient> ClientAlsEditor()
    {
        var client = NieuweClient();
        var email = $"editor_{Guid.NewGuid()}@test.nl";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roleManager.RoleExistsAsync("Editor"))
            await roleManager.CreateAsync(new IdentityRole("Editor"));
        var user = await userManager.FindByEmailAsync(email);
        if (user != null)
            await userManager.AddToRoleAsync(user, "Editor");

        await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, "Wachtwoord1"));
        return client;
    }

    // ── GET alle ──────────────────────────────────────────────────
    [Fact]
    public async Task GetAll_ZonderLogin_Geeft200()
    {
        // Arrange
        var client = NieuweClient();

        // Act
        var response = await client.GetAsync("/api/projects");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_GeeftLijst()
    {
        // Arrange
        var client = NieuweClient();

        // Act
        var response = await client.GetAsync("/api/projects");
        var lijst = await response.Content.ReadFromJsonAsync<List<ProjectResponseDto>>();

        // Assert
        Assert.NotNull(lijst);
    }

    // ── GET op id ─────────────────────────────────────────────────
    [Fact]
    public async Task GetById_OnbekendId_Geeft404()
    {
        // Arrange
        var client = NieuweClient();

        // Act
        var response = await client.GetAsync("/api/projects/999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── POST zonder login → 401 ───────────────────────────────────
    [Fact]
    public async Task Post_ZonderLogin_Geeft401()
    {
        // Arrange
        var client = NieuweClient();
        var dto = new ProjectCreateDto("Titel", "Beschrijving", "HTML", "", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // ── POST als Gast → 403 ───────────────────────────────────────
    [Fact]
    public async Task Post_AlsGast_Geeft403()
    {
        // Arrange
        var client = NieuweClient();
        var email = $"gast_{Guid.NewGuid()}@test.nl";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));
        await client.PostAsJsonAsync("/api/auth/login", new LoginDto(email, "Wachtwoord1"));
        var dto = new ProjectCreateDto("Titel", "Beschrijving", "HTML", "", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── POST als Editor → 201 ─────────────────────────────────────
    [Fact]
    public async Task Post_AlsEditor_Geeft201MetProject()
    {
        // Arrange
        var client = await ClientAlsEditor();
        var dto = new ProjectCreateDto("Portfoliosite", "Beschrijving", "HTML / CSS", "", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var project = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();
        Assert.NotNull(project);
        Assert.Equal("Portfoliosite", project.Titel);
        Assert.True(project.Id > 0);
        Assert.NotNull(response.Headers.Location);
        using var publiekeClient = NieuweClient();
        var opgeslagen = await publiekeClient.GetFromJsonAsync<ProjectResponseDto>(response.Headers.Location);
        Assert.Equal(project, opgeslagen);
    }

    // ── PUT als Editor ────────────────────────────────────────────
    [Fact]
    public async Task Put_AlsEditor_WijzigtProject()
    {
        // Arrange
        var client = await ClientAlsEditor();
        var aangemaakt = await client.PostAsJsonAsync("/api/projects",
            new ProjectCreateDto("Origineel", "Beschrijving", "HTML", "", DateTime.Now));
        var project = await aangemaakt.Content.ReadFromJsonAsync<ProjectResponseDto>();
        var updateDto = new ProjectUpdateDto("Gewijzigd", "Beschrijving", "HTML", "", DateTime.Now);

        // Act
        var response = await client.PutAsJsonAsync($"/api/projects/{project!.Id}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gewijzigd = await response.Content.ReadFromJsonAsync<ProjectResponseDto>();
        Assert.Equal("Gewijzigd", gewijzigd!.Titel);
        using var publiekeClient = NieuweClient();
        var opgeslagen = await publiekeClient.GetFromJsonAsync<ProjectResponseDto>($"/api/projects/{project.Id}");
        Assert.Equal(gewijzigd, opgeslagen);
    }

    // ── PUT onbekend id ───────────────────────────────────────────
    [Fact]
    public async Task Put_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await ClientAlsEditor();
        var dto = new ProjectUpdateDto("Titel", "Beschrijving", "HTML", "", DateTime.Now);

        // Act
        var response = await client.PutAsJsonAsync("/api/projects/999", dto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── DELETE als Editor → 204 ───────────────────────────────────
    [Fact]
    public async Task Delete_AlsEditor_Geeft204()
    {
        // Arrange
        var client = await ClientAlsEditor();
        var aangemaakt = await client.PostAsJsonAsync("/api/projects",
            new ProjectCreateDto("Te verwijderen", "Beschrijving", "HTML", "", DateTime.Now));
        var project = await aangemaakt.Content.ReadFromJsonAsync<ProjectResponseDto>();

        // Act
        var response = await client.DeleteAsync($"/api/projects/{project!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // ── DELETE → GET geeft 404 ────────────────────────────────────
    [Fact]
    public async Task Delete_DaadwerkelijkVerwijderd_GetGeeft404()
    {
        // Arrange
        var client = await ClientAlsEditor();
        var aangemaakt = await client.PostAsJsonAsync("/api/projects",
            new ProjectCreateDto("Verwijder mij", "Beschrijving", "HTML", "", DateTime.Now));
        var project = await aangemaakt.Content.ReadFromJsonAsync<ProjectResponseDto>();
        await client.DeleteAsync($"/api/projects/{project!.Id}");

        // Act
        var response = await client.GetAsync($"/api/projects/{project.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_MetOntbrekendeTitel_Geeft400()
    {
        // Arrange
        using var client = await ClientAlsEditor();

        // Act
        var response = await client.PostAsJsonAsync("/api/projects", new { inhoud = "Alleen een beschrijving" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
