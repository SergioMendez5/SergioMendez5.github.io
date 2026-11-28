# Portfolio API

De ASP.NET Core 10 API gebruikt SQL Server Express, EF Core en ASP.NET Core Identity.

## Database en API starten

1. Start de lokale SQL Server-instantie `SQLEXPRESS`. De standaardverbinding in `appsettings.json` gebruikt Windows-authenticatie.
2. Open een terminal in de hoofdmap van de repository. Installeer EF Core CLI als die nog ontbreekt.

   ```powershell
   dotnet tool install --global dotnet-ef --version 10.0.14
   ```

3. Pas de migratie toe en start de API.

   ```powershell
   dotnet ef database update --project backend --startup-project backend
   dotnet run --project backend
   ```

   Bij het starten past de API eventuele openstaande migraties toe en maakt ze `Gast`, `Editor` en `Admin` aan. Open [Swagger UI](http://localhost:5242/swagger).

De standaarddatabase is `PortfolioDbV4`. De eerdere `PortfolioDb` is aangemaakt met `EnsureCreated()` en heeft geen migratiegeschiedenis. De nieuwe database begint leeg. Bestaande portfolio-items en accounts blijven in de oude database en kunnen indien nodig afzonderlijk worden overgezet.

## Lokale testaccounts

Registreer accounts via Swagger of open een tweede PowerShell terwijl de API draait en voer vanuit de repository uit:

```powershell
.\backend\seed.ps1
sqlcmd -S "localhost\SQLEXPRESS" -E -C -b -d PortfolioDbV4 -i backend/seed-rollen.sql
```

Het PowerShell-script vraagt lokaal om een wachtwoord voor elk van de drie accounts. Het SQL-script geeft `editor@portfolio.nl` de rol Editor en `admin@portfolio.nl` de rol Admin. Open het SQL-script in SQL Server Management Studio als je geen `sqlcmd` hebt, selecteer database `PortfolioDbV4` en voer het script uit. `gast@portfolio.nl` houdt alleen Gast. Log opnieuw in nadat je een rol hebt aangepast. Bij testen in Swagger kun je tussendoor `POST /api/auth/logout` uitvoeren.

## Tests en coverage

```powershell
dotnet test tests/PortfolioApi.Tests.csproj
dotnet test tests/PortfolioApi.Tests.csproj --collect "XPlat Code Coverage"
```

De HTTP-tests draaien via `WebApplicationFactory` met de echte Identity-configuratie, een geïsoleerde EF Core InMemory-database en tijdelijke cookiesleutels. SQL Server is voor deze tests niet nodig. Het coveragebestand `coverage.cobertura.xml` komt onder `tests/TestResults`.

## Routes en testmatrix

De testnamen staan zonder namespace. Schrijfroutes geven vóór verwerking van de gegevens 401 bij een ontbrekende aanmelding en 403 bij een aangemelde Gast.

| Methode en route | Toegang | HTTP-resultaten | xUnit-test |
|---|---|---|---|
| GET /api/projects | Iedereen | 200 | ProjectsTests.GetAll_ZonderLogin_Geeft200 |
| GET /api/projects/{id} | Iedereen | 200, 404 | ProjectsTests.Post_AlsEditor_Geeft201MetProject, GetById_OnbekendId_Geeft404 |
| POST /api/projects | Editor of Admin | 201, 400, 401, 403 | ProjectsTests.Post_AlsEditor_Geeft201MetProject, Post_MetOntbrekendeTitel_Geeft400, Post_ZonderLogin_Geeft401, Post_AlsGast_Geeft403 |
| PUT /api/projects/{id} | Editor of Admin | 200, 400, 401, 403, 404 | ProjectsTests.Put_AlsEditor_WijzigtProject, Put_OnbekendId_Geeft404 |
| DELETE /api/projects/{id} | Editor of Admin | 204, 401, 403, 404 | ProjectsTests.Delete_AlsEditor_Geeft204, Delete_DaadwerkelijkVerwijderd_GetGeeft404 |
| GET /api/blogposts | Iedereen | 200 | BlogpostsTests.GetAll_ZonderLogin_Geeft200 |
| GET /api/blogposts/{id} | Iedereen | 200, 404 | BlogpostsTests.Post_AlsAdmin_Geeft201MetBlogpost, GetById_OnbekendId_Geeft404 |
| POST /api/blogposts | Editor of Admin | 201, 400, 401, 403 | BlogpostsTests.Post_AlsAdmin_Geeft201MetBlogpost, Post_MetOntbrekendeTitel_Geeft400, Post_ZonderLogin_Geeft401, Post_AlsGast_Geeft403 |
| PUT /api/blogposts/{id} | Editor of Admin | 200, 400, 401, 403, 404 | BlogpostsTests.Put_AlsAdmin_WijzigtBlogpost, Put_OnbekendId_Geeft404 |
| DELETE /api/blogposts/{id} | Editor of Admin | 204, 401, 403, 404 | BlogpostsTests.Delete_AlsAdmin_Geeft204, Delete_DaadwerkelijkVerwijderd_GetGeeft404 |
| POST /api/auth/register | Iedereen | 200, 400 | AuthTests.Register_MetGeldigeGegevens_Geeft200, Register_MetTeKortWachtwoord_Geeft400 |
| POST /api/auth/login | Iedereen | 200 met cookie, 401 | AuthTests.Login_NaRegistratie_Geeft200, Login_MetOnbekendeGebruiker_Geeft401 |

De POST- en PUT-tests lezen na de schrijfactie het item met een afzonderlijke publieke client terug. De DELETE-tests controleren dat het item daarna 404 geeft.

## Testuitvoer en dekking

Release-testrun van 28 november 2026 met de opdracht `dotnet test tests/PortfolioApi.Tests.csproj -c Release --collect "XPlat Code Coverage"`:

```text
Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27
```

Coverlet rapporteerde 240 van 1.278 regels (18,77%) voor de hele assembly. Daarin zitten ook de gegenereerde EF Core-migratie, de modelsnapshot en OpenAPI-code. In dezelfde meting zijn 136 van 144 regels (94,44%) in de controllers en services geraakt. Daarvan zijn 64 van 72 regels van de controllers en 72 van 72 regels van de services geraakt. De HTTP-suite gebruikt InMemory en meet daarom de uitvoering van SQL Server-migraties en het relationele registratiepad niet.
