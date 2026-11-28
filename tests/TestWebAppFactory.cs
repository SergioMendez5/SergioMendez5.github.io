using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PortfolioApi.Data;

namespace PortfolioApi.Tests;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Verwijder ALLES wat met SQL Server DbContext te maken heeft
            var teVerwijderen = services
                .Where(d =>
                    d.ServiceType.FullName != null &&
                    (d.ServiceType.FullName.Contains("PortfolioDbContext") ||
                     d.ServiceType.FullName.Contains("DbContextOptions") ||
                     d.ServiceType.FullName.Contains("IDbContextFactory") ||
                     d.ServiceType.FullName.Contains("SqlServer") ||
                     (d.ImplementationType != null &&
                      d.ImplementationType.FullName != null &&
                      d.ImplementationType.FullName.Contains("SqlServer"))))
                .ToList();

            foreach (var d in teVerwijderen)
                services.Remove(d);

            // InMemory database
            services.AddDbContext<PortfolioDbContext>(options =>
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));

            // Seed rollen bij startup via IHostedService
            services.AddHostedService<RollenSeedService>();
        });

        builder.UseEnvironment("Development");
    }

    public HttpClient MaakClientMetCookies()
    {
        return CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });
    }
}

// Maakt de rollen aan zodra de applicatie opstart
public class RollenSeedService : IHostedService
{
    private readonly IServiceProvider _services;

    public RollenSeedService(IServiceProvider services)
    {
        _services = services;
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        using var scope = _services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { "Gast", "Editor", "Admin" })
        {
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole(rol));
        }
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
