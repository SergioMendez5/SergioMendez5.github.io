using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using PortfolioApi.Data;
using PortfolioApi.Entities;
using PortfolioApi.Services;

var builder = WebApplication.CreateBuilder(args);

var requireCsrf = builder.Configuration.GetValue("Security:RequireCsrf", !builder.Environment.IsDevelopment());
var secureCookies = !builder.Environment.IsDevelopment() && !builder.Configuration.GetValue<bool>("Security:AllowHttpCookies");
var cookiePolicy = secureCookies ? CookieSecurePolicy.Always : CookieSecurePolicy.SameAsRequest;

builder.Services.AddControllersWithViews(options =>
{
    if (requireCsrf)
        options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = cookiePolicy;
});

builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequireDigit = true;
    options.Password.RequiredLength = 6;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequireUppercase = false;
})
.AddEntityFrameworkStores<PortfolioDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.Cookie.SecurePolicy = cookiePolicy;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Events.OnRedirectToLogin = context =>
    {
        context.Response.StatusCode = 401;
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        context.Response.StatusCode = 403;
        return Task.CompletedTask;
    };
});

builder.Services.AddScoped<IProjectService, ProjectService>();
builder.Services.AddScoped<IBlogpostService, BlogpostService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Database en rollen aanmaken bij opstarten
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();

    if (db.Database.IsSqlServer())
    {
        // Azure SQL kan tijdelijk onbereikbaar zijn terwijl de serverless database opstart.
        var sqlStartup = new SqlServerRetryingExecutionStrategy(db);
        await sqlStartup.ExecuteAsync(() => db.Database.OpenConnectionAsync());
        await db.Database.MigrateAsync();
    }

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    foreach (var rol in new[] { "Gast", "Editor", "Admin" })
    {
        if (await roleManager.RoleExistsAsync(rol))
            continue;

        var resultaat = await roleManager.CreateAsync(new IdentityRole(rol));
        if (!resultaat.Succeeded && !await roleManager.RoleExistsAsync(rol))
            throw new InvalidOperationException($"De Identity-rol {rol} kon niet worden aangemaakt.");
    }
}

app.Run();

// Maakt Program toegankelijk voor het testproject
public partial class Program { }
