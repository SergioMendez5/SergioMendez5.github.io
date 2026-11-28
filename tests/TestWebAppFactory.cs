using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PortfolioApi.Data;

namespace PortfolioApi.Tests;

public class TestWebAppFactory : WebApplicationFactory<Program>
{
    // Vaste naam per factory-instantie zodat alle clients dezelfde database gebruiken
    private readonly string _dbNaam = "TestDb_" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            // Verwijder ALLES wat met SQL Server of DbContext te maken heeft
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

            // InMemory database met vaste naam voor deze factory
            services.AddDbContext<PortfolioDbContext>(options =>
                options.UseInMemoryDatabase(_dbNaam));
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
