using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Data;

namespace PortfolioApi.Tests;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Verwijder ALLE DbContext en database provider registraties
            var teVerwijderen = services
                .Where(d =>
                    d.ServiceType == typeof(DbContextOptions<PortfolioDbContext>) ||
                    d.ServiceType == typeof(DbContextOptions) ||
                    d.ServiceType == typeof(PortfolioDbContext) ||
                    (d.ServiceType.FullName != null && (
                        d.ServiceType.FullName.Contains("DbContextOptions") ||
                        d.ServiceType.FullName.Contains("DatabaseProvider") ||
                        d.ServiceType.FullName.Contains("SqlServer") ||
                        d.ServiceType.FullName.Contains("InMemory"))))
                .ToList();

            foreach (var d in teVerwijderen)
                services.Remove(d);

            // Voeg InMemory toe met unieke naam per instantie
            services.AddDbContext<PortfolioDbContext>(options =>
            {
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid());
            });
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
