# Portfolio API

De ASP.NET Core 10 API gebruikt SQL Server Express, EF Core en ASP.NET Core Identity. Deze stappen zijn voor Windows.

## 1. Downloads en installatie

1. Installeer de **.NET 10 SDK** voor Windows. Kies onder **SDK** de installer voor je pc. [Download .NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
2. Installeer **SQL Server Express**. Gebruik de naam `SQLEXPRESS` voor de instantie en voeg tijdens de installatie je eigen Windows-gebruiker toe als SQL Server-beheerder. Het project gebruikt Windows-authenticatie. [Download SQL Server Express](https://www.microsoft.com/en-us/sql-server/sql-server-downloads)
3. Installeer **Git voor Windows** als je de repository nog moet ophalen met `git clone`. [Download Git voor Windows](https://git-scm.com/install/windows)
4. Installeer **sqlcmd** als je de rollen Editor en Admin via de terminal wilt toekennen. Open PowerShell en voer `winget install sqlcmd` uit. Als je al SQL Server Management Studio (SSMS) gebruikt, kun je daarmee dezelfde SQL uitvoeren. [Installatie van sqlcmd](https://learn.microsoft.com/en-us/sql/tools/sqlcmd/sqlcmd-download-install)
5. Open na de installaties een nieuw venster van **Windows PowerShell**. Installeer de EF Core CLI eenmalig als `dotnet ef --version` aangeeft dat het commando ontbreekt.

   ```powershell
   dotnet --version
   dotnet ef --version
   ```

   ```powershell
   dotnet tool install --global dotnet-ef --version 10.0.14
   ```

## 2. Project ophalen

Voer dit uit in **Windows PowerShell** als je de repository nog niet op je pc hebt:

```powershell
Set-Location $env:USERPROFILE
git clone https://github.com/SergioMendez5/SergioMendez5.github.io.git
Set-Location "$env:USERPROFILE\SergioMendez5.github.io"
```

Heb je de repository al? Open de bestaande hoofdmap, waar `Portfolio.slnx` staat. Als je de map op dezelfde plek hebt opgeslagen als hierboven, voer dit uit:

```powershell
Set-Location "$env:USERPROFILE\SergioMendez5.github.io"
```

## 3. Database instellen en API starten

Open **Services** in Windows en controleer of **SQL Server (SQLEXPRESS)** op **Running** staat. Start de service als die is gestopt.

Voer vanuit de hoofdmap van het project de volgende regels uit. `dotnet ef database update` past de initiële Identity-migratie toe op `PortfolioDbV4`.

```powershell
cd backend
dotnet restore
dotnet ef database update
dotnet run
```

Laat de terminal open. Zodra `Now listening on:` verschijnt, open je [Swagger UI](http://localhost:5242/swagger). Probeer daar `GET /api/projects` of `GET /api/blogposts`. Op een lege database geeft de route HTTP 200 met een lege lijst.

Bij een volgende start zijn vanuit de hoofdmap deze twee commando’s voldoende:

```powershell
cd backend
dotnet run
```

De API past bij het starten eventuele openstaande migraties toe en maakt de rollen Gast, Editor en Admin aan. De eerdere `PortfolioDb` blijft beschikbaar voor bestaande accounts en portfolio-items. `PortfolioDbV4` begint leeg.

## 4. Lokale accounts en rollen instellen

Laat de API draaien en open een **tweede Windows PowerShell-venster**. Voer vanuit de hoofdmap van de repository dit uit:

```powershell
.\backend\seed.ps1
sqlcmd -S "localhost\SQLEXPRESS" -E -C -I -b -d PortfolioDbV4 -i backend/seed-rollen.sql
```

Het eerste commando registreert drie accounts en vraagt voor elk account om een lokaal wachtwoord. Als je de accounts al hebt geregistreerd, voer dan alleen het tweede commando uit. Gebruik je SSMS, open dan `backend/seed-rollen.sql`, verbind met `localhost\SQLEXPRESS`, selecteer `PortfolioDbV4` en voer het script uit.

| Account | Rol na het uitvoeren van de stappen |
|---|---|
| `gast@portfolio.nl` | Gast |
| `editor@portfolio.nl` | Gast en Editor |
| `admin@portfolio.nl` | Gast en Admin |

Meld je in Swagger aan via `POST /api/auth/login`. Log uit via `POST /api/auth/logout` voordat je een ander account gebruikt. Log na een rolwijziging opnieuw in zodat de sessie de bijgewerkte rol krijgt.

## 5. Tests en coverage uitvoeren

Voer vanuit de hoofdmap van de repository uit:

```powershell
dotnet test tests/PortfolioApi.Tests.csproj
```

Voer voor een run met coverage uit:

```powershell
dotnet test tests/PortfolioApi.Tests.csproj --collect "XPlat Code Coverage"
```

De HTTP-tests gebruiken `WebApplicationFactory`, de echte Identity-configuratie, een geïsoleerde EF Core InMemory-database en tijdelijke cookiesleutels. Voor de tests hoeft de lokale SQL Server-service niet te draaien. Het bestand `coverage.cobertura.xml` staat na de coverage-run onder `tests/TestResults`.

## React-frontend voor opdracht 5

Installeer een Node.js-versie die Vite 8 ondersteunt (Node.js 22.12 of hoger in de 22-reeks, of een nieuwere ondersteunde versie). Open twee PowerShell-vensters in de hoofdmap. Start SQL Server en gebruik de eerder beschreven roltoekenning voor Editor en Admin.

**Terminal 1 — API en database**

```powershell
cd backend
dotnet run
```

**Terminal 2 — React**

```powershell
cd frontend
npm ci
npm run dev
```

Open [React](http://localhost:5173). Vite stuurt `/api` door naar ASP.NET Core op poort 5242. Voor de browser komen de pagina en API-aanroepen van dezelfde origin. De browser beheert de Identity-cookie. React bewaart de gebruiker alleen in het geheugen en vraagt na herladen `GET /api/auth/me` op. De API geeft de naam en rollen uit de aangemelde identiteit terug.

```text
GET: React-detailpagina → API-module → Vite-proxy → controller → EF Core → SQL Server
POST: React-formulier → API-module + cookie → Identity → rolcontrole → controller → EF Core → SQL Server
```

De beheerknoppen volgen de aangemelde rol. De ASP.NET Core-API handhaaft de rolregels bij iedere schrijfactie. Bij deployment moeten HTTPS, Secure/HttpOnly, de SameSite-instelling, de origin van de frontend en CSRF-bescherming voor cookie-geauthenticeerde schrijfacties worden ingericht en samen worden getest. De lokale HTTP-proxy is een ontwikkelconfiguratie.

**Build en tests vanuit de hoofdmap**

```powershell
npm --prefix frontend run build
dotnet test tests/PortfolioApi.Tests.csproj
```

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
Passed!  - Failed:     0, Passed:    26, Skipped:     0, Total:    26
```

Coverlet rapporteerde 240 van 1.062 regels (22,59%) voor de hele assembly. Daarin zitten ook de gegenereerde EF Core-migratie en de modelsnapshot. In dezelfde meting zijn 136 van 144 regels (94,44%) in de controllers en services geraakt. Daarvan zijn 64 van 72 regels van de controllers en 72 van 72 regels van de services geraakt. De HTTP-suite gebruikt InMemory en meet daarom de uitvoering van SQL Server-migraties en het relationele registratiepad niet.

## Docker en Azure voor opdracht 6

Volg de [instructies voor Docker Compose en Azure](docs/opdracht-6.md) voor de lokale containers, database, testrollen en publicatie via GitHub Actions.
