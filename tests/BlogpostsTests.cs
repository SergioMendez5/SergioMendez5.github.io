using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.DTOs;
using PortfolioApi.Entities;

namespace PortfolioApi.Tests;

public class BlogpostsTests : IClassFixture<TestWebAppFactory>
{
    private readonly TestWebAppFactory _factory;

    public BlogpostsTests(TestWebAppFactory factory)
    {
        _factory = factory;
    }

    private HttpClient NieuweClient() => _factory.MaakClientMetCookies();

    private async Task<HttpClient> ClientAlsAdmin()
    {
        var client = NieuweClient();
        var email = $"admin_{Guid.NewGuid()}@test.nl";
        await client.PostAsJsonAsync("/api/auth/register", new RegisterDto(email, "Wachtwoord1"));

        using var scope = _factory.Services.CreateScope();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        if (!await roleManager.RoleExistsAsync("Admin"))
            await roleManager.CreateAsync(new IdentityRole("Admin"));
        var user = await userManager.FindByEmailAsync(email);
        if (user != null)
            await userManager.AddToRoleAsync(user, "Admin");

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
        var response = await client.GetAsync("/api/blogposts");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_GeeftLijst()
    {
        // Arrange
        var client = NieuweClient();

        // Act
        var response = await client.GetAsync("/api/blogposts");
        var lijst = await response.Content.ReadFromJsonAsync<List<BlogpostResponseDto>>();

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
        var response = await client.GetAsync("/api/blogposts/999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── POST zonder login → 401 ───────────────────────────────────
    [Fact]
    public async Task Post_ZonderLogin_Geeft401()
    {
        // Arrange
        var client = NieuweClient();
        var dto = new BlogpostCreateDto("Titel", "Inhoud van de post", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", dto);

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
        var dto = new BlogpostCreateDto("Titel", "Inhoud van de post", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    // ── POST als Admin → 201 ──────────────────────────────────────
    [Fact]
    public async Task Post_AlsAdmin_Geeft201MetBlogpost()
    {
        // Arrange
        var client = await ClientAlsAdmin();
        var dto = new BlogpostCreateDto("Mijn eerste blogpost", "Inhoud van de post", DateTime.Now);

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", dto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var blogpost = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        Assert.NotNull(blogpost);
        Assert.Equal("Mijn eerste blogpost", blogpost.Titel);
        Assert.True(blogpost.Id > 0);
        Assert.NotNull(response.Headers.Location);
        using var publiekeClient = NieuweClient();
        var opgeslagen = await publiekeClient.GetFromJsonAsync<BlogpostResponseDto>(response.Headers.Location);
        Assert.Equal(blogpost, opgeslagen);
    }

    // ── PUT als Admin ─────────────────────────────────────────────
    [Fact]
    public async Task Put_AlsAdmin_WijzigtBlogpost()
    {
        // Arrange
        var client = await ClientAlsAdmin();
        var aangemaakt = await client.PostAsJsonAsync("/api/blogposts",
            new BlogpostCreateDto("Origineel", "Inhoud", DateTime.Now));
        var blogpost = await aangemaakt.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        var updateDto = new BlogpostUpdateDto("Gewijzigd", "Inhoud", DateTime.Now);

        // Act
        var response = await client.PutAsJsonAsync($"/api/blogposts/{blogpost!.Id}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var gewijzigd = await response.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        Assert.Equal("Gewijzigd", gewijzigd!.Titel);
        using var publiekeClient = NieuweClient();
        var opgeslagen = await publiekeClient.GetFromJsonAsync<BlogpostResponseDto>($"/api/blogposts/{blogpost.Id}");
        Assert.Equal(gewijzigd, opgeslagen);
    }

    // ── PUT onbekend id ───────────────────────────────────────────
    [Fact]
    public async Task Put_OnbekendId_Geeft404()
    {
        // Arrange
        var client = await ClientAlsAdmin();
        var dto = new BlogpostUpdateDto("Titel", "Inhoud", DateTime.Now);

        // Act
        var response = await client.PutAsJsonAsync("/api/blogposts/999", dto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ── DELETE als Admin → 204 ────────────────────────────────────
    [Fact]
    public async Task Delete_AlsAdmin_Geeft204()
    {
        // Arrange
        var client = await ClientAlsAdmin();
        var aangemaakt = await client.PostAsJsonAsync("/api/blogposts",
            new BlogpostCreateDto("Te verwijderen", "Inhoud", DateTime.Now));
        var blogpost = await aangemaakt.Content.ReadFromJsonAsync<BlogpostResponseDto>();

        // Act
        var response = await client.DeleteAsync($"/api/blogposts/{blogpost!.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }

    // ── DELETE → GET geeft 404 ────────────────────────────────────
    [Fact]
    public async Task Delete_DaadwerkelijkVerwijderd_GetGeeft404()
    {
        // Arrange
        var client = await ClientAlsAdmin();
        var aangemaakt = await client.PostAsJsonAsync("/api/blogposts",
            new BlogpostCreateDto("Verwijder mij", "Inhoud", DateTime.Now));
        var blogpost = await aangemaakt.Content.ReadFromJsonAsync<BlogpostResponseDto>();
        await client.DeleteAsync($"/api/blogposts/{blogpost!.Id}");

        // Act
        var response = await client.GetAsync($"/api/blogposts/{blogpost.Id}");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Post_MetOntbrekendeTitel_Geeft400()
    {
        // Arrange
        using var client = await ClientAlsAdmin();

        // Act
        var response = await client.PostAsJsonAsync("/api/blogposts", new { inhoud = "Alleen een beschrijving" });

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
