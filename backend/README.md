# PortfolioApi — ASP.NET Core Web API backend

Backend voor de portfoliosite van Sergio Mendez.

## Technische gegevens

- **.NET-versie:** .NET 10.0
- **API-stijl:** Controllers met lagen (Controllers → Services → Data)
- **Database:** SQL Server (SQLEXPRESS)
- **ORM:** Entity Framework Core
- **Authenticatie:** ASP.NET Core Identity met cookie-authenticatie

## Codestructuur

```
backend/
├── Controllers/      HTTP-afhandeling
│   ├── AuthController.cs         Register, login, logout
│   ├── ProjectsController.cs     CRUD voor projecten
│   └── BlogpostsController.cs    CRUD voor blogposts
├── Services/         Businesslogica + DTO-mapping
│   ├── IProjectService.cs
│   ├── ProjectService.cs
│   ├── IBlogpostService.cs
│   └── BlogpostService.cs
├── Data/             EF Core DbContext
│   ├── PortfolioDbContext.cs
│   └── PortfolioDbContextFactory.cs
├── Entities/         Databasemodellen
│   ├── ApplicationUser.cs
│   ├── Project.cs
│   └── Blogpost.cs
├── DTOs/             Invoer- en uitvoer-DTO's
│   ├── AuthDtos.cs
│   ├── ProjectDtos.cs
│   └── BlogpostDtos.cs
├── Program.cs        Configuratie (DI, Swagger, Identity, DbContext)
├── appsettings.json  Connection string
├── seed.ps1          Script om testgebruikers aan te maken
└── seed-rollen.sql   SQL om Editor en Admin rollen toe te kennen
```

## SQL Server configureren

De connection string staat in `appsettings.json`:

```
Server=localhost\SQLEXPRESS;Database=PortfolioDb;Trusted_Connection=True;TrustServerCertificate=True;
```

De database en rollen worden automatisch aangemaakt bij het opstarten van de applicatie.

## Starten

```
cd backend
dotnet run
```

Swagger UI: http://localhost:5242/swagger

## Testgebruikers aanmaken

**Stap 1 — Gebruikers registreren (terwijl de API draait):**

```
.\seed.ps1
```

**Stap 2 — Editor en Admin rollen toekennen via sqlcmd:**

```
sqlcmd -S "localhost\SQLEXPRESS" -C -d PortfolioDb -i seed-rollen.sql
```

Testgebruikers:
- `gast@portfolio.nl` / `Wachtwoord1` — rol: Gast
- `editor@portfolio.nl` / `Wachtwoord1` — rollen: Gast + Editor
- `admin@portfolio.nl` / `Wachtwoord1` — rollen: Gast + Admin

## Rollen en toegang

| Route | Methode | Toegang |
|-------|---------|---------|
| /api/projects | GET | Iedereen |
| /api/projects/{id} | GET | Iedereen |
| /api/projects | POST | Editor, Admin |
| /api/projects/{id} | PUT | Editor, Admin |
| /api/projects/{id} | DELETE | Editor, Admin |
| /api/blogposts | GET | Iedereen |
| /api/blogposts/{id} | GET | Iedereen |
| /api/blogposts | POST | Editor, Admin |
| /api/blogposts/{id} | PUT | Editor, Admin |
| /api/blogposts/{id} | DELETE | Editor, Admin |
| /api/auth/register | POST | Iedereen |
| /api/auth/login | POST | Iedereen |
| /api/auth/logout | POST | Iedereen |

## Tests uitvoeren

```
cd tests
dotnet test
```

Tests draaien met een InMemory database en zijn geïsoleerd van de productiedatabase. De GitHub Actions workflow draait de tests automatisch bij elke push.
