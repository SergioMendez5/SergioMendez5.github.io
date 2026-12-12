# Opdracht 6 — Docker en Azure

## Lokaal met Docker Compose

Installeer Docker Desktop met de WSL 2-backend en gebruik Linux-containers op een x64-pc. Start Docker Desktop. Open PowerShell in de hoofdmap van de repository.

```powershell
docker version
docker compose version
Copy-Item .env.example .env
notepad .env
```

Vul `MSSQL_SA_PASSWORD` in met een zelfgekozen lokaal wachtwoord van minstens 16 tekens, met hoofdletters, kleine letters, cijfers en een koppelteken. Gebruik alleen deze tekens, zodat het wachtwoord veilig in de lokale connection string past. Houd `.env` lokaal. Open een Chrome-browser op dezelfde pc.

```powershell
docker compose up -d --build
docker compose ps
docker compose logs backend
```

Open [de portfolio](http://localhost:8085). SQL Server kan de eerste keer langer nodig hebben. De API wacht op de database via de Compose-healthcheck, voert de EF Core-migraties uit en maakt de drie rollen aan. De frontend serveert de React-productiebuild en stuurt `/api/` via Nginx door naar de interne API. De database en API hebben lokaal geen directe hostpoort.

Registreer `gast@portfolio.nl`, `editor@portfolio.nl` en `admin@portfolio.nl` op de website. Ken de testrollen lokaal toe:

```powershell
Get-Content backend/seed-rollen.sql -Raw | docker compose exec -T database sh -c 'SQLCMDPASSWORD="$MSSQL_SA_PASSWORD" /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -I -b -d PortfolioDbV4'
```

Log uit en opnieuw in na roltoekenning. Maak als Editor of Admin een project of blogpost aan en bewaar de titel en detail-URL. Leg de drie draaiende services en het item vast. Vervang de containers en open dezelfde detail-URL:

```powershell
docker compose down
docker compose up -d --build
docker compose ps
```

Het benoemde volume `portfolio-sql` blijft bestaan bij `docker compose down`. Leg hetzelfde item na de vervanging vast. Gebruik voor dit scenario geen `-v`.

## Azure voorbereiden

1. Maak een resourcegroep, **Azure Container Registry** (ACR), **Azure Container Apps Environment** en **Azure SQL Database** aan. Gebruik voor ACR een registry met **RBAC Registry Permissions**. Kies een Azure SQL-netwerkopzet die verbinding vanuit de Container Apps-omgeving toestaat, bijvoorbeeld via een virtueel netwerk en private endpoint. Controleer de prijzen en stel een budgetmelding in.
2. Schakel in de Container Apps Environment **peer-to-peer encryption** in. Maak in diezelfde omgeving twee apps aan die eerst een publieke voorbeeldimage gebruiken. Voor de **frontend** kies je externe HTTPS-ingress met doelpoort 80. Voor de **API** kies je interne ingress met doelpoort 8080. Gebruik **Single revision mode** en maximaal één replica per app. De frontend gebruikt de korte appnaam om de API te vinden. Azure versleutelt dat verkeer binnen de omgeving.
3. Configureer beide apps voor toegang tot ACR via een managed identity met **AcrPull** op de registry. Voeg in de backend-app een secret `sql-connection` toe met de Azure SQL-connectionstring. Gebruik versleuteling en laat het servercertificaat controleren, bijvoorbeeld met `Encrypt=True;TrustServerCertificate=False`. Gebruik voor de demo een databasegebruiker die in de gekozen database migraties mag toepassen en gegevens mag lezen en schrijven. De API voert migraties bij het starten uit.
4. Maak in GitHub onder **Settings → Environments** een environment `azure` aan. Beperk die tot de branch `main`. Stel Microsoft Entra-federatie voor die GitHub-environment in. Geef de workflowidentiteit `Microsoft.App/containerApps/read` en `Microsoft.App/containerApps/write` op elk van de twee bestaande apps. Geef op de registry **Reader** en **AcrPush**.
5. Voeg aan de GitHub-environment de secrets `AZURE_CLIENT_ID`, `AZURE_TENANT_ID` en `AZURE_SUBSCRIPTION_ID` toe. Voeg de variabelen `AZURE_RESOURCE_GROUP`, `ACR_NAME`, `AZURE_API_APP` en `AZURE_FRONTEND_APP` toe met de namen van je resources. Het SQL-wachtwoord staat alleen in het Azure Container Apps-secret.

- [Microsoft Learn over OIDC](https://learn.microsoft.com/en-us/azure/developer/github/connect-from-azure-openid-connect)
- [Microsoft Learn over Container Apps-secrets](https://learn.microsoft.com/azure/container-apps/manage-secrets)

## Publiceren en controleren

Open **Actions → Controle en Azure-publicatie → Run workflow** op `main`. Bij pushes en pull requests lopen de build en tests automatisch. Een handmatig gestarte run publiceert alleen als de tests en React-productiebuild groen zijn.

De workflow pusht de frontend- en backendimage met de commit-SHA naar ACR en werkt de twee Container Apps bij. Open de URL uit de samenvatting van de run. Registreer demoaccounts op de live website. Voer `backend/seed-rollen.sql` op de Azure SQL Database uit via een toegestane beheerverbinding. Log daarna opnieuw in. Controleer de volgende scenario's:

| Scenario | Verwacht resultaat |
|---|---|
| Projecten en blogposts anoniem lezen | Lijsten en details werken. Een ingevoerde detail-URL werkt ook na herladen. |
| Registreren, inloggen en uitloggen | Nieuw account is Gast. Sessie herstelt na herladen en verdwijnt na uitloggen. |
| Schrijven zonder login of als Gast | De API geeft 401 of 403. |
| Schrijven als Editor of Admin met de geldige CSRF-token | Projecten en blogposts zijn aan te maken, te wijzigen en te verwijderen. |
| Schrijven als Editor of Admin zonder geldige CSRF-token | De API weigert het verzoek. |
| Tweede publicatie | De zichtbare wijziging staat online en het vóór publicatie aangemaakte item bestaat nog. |

Voor de tweede run maak je eerst online een item aan. Commit en push daarna een kleine wijziging in de footer. Start **dezelfde workflow** opnieuw en bewaar de links naar beide runs en hun commits. Leg de gewijzigde footer en het eerdere item vast. Opnieuw inloggen na een revisiewissel is toegestaan.

## Architectuur en twee keuzes

```text
Lokaal   Browser → Nginx + React → ASP.NET Core → SQL Server + benoemd volume
Azure    Browser → HTTPS → Container App frontend → versleuteld intern verkeer
                           (Nginx + React)         → Container App API → Azure SQL Database

GitHub Actions → backendtests en React-build → ACR → beide Container Apps
```

- **Dezelfde origin voor React en de API.** De browser gebruikt relatieve `/api/`-routes. Nginx stuurt ze door, zodat de cookie en CSRF-token via dezelfde publieke origin werken. De API gebruikt in Azure `Secure`- en `HttpOnly`-cookies. React haalt per schrijfactie een antiforgery-token op en stuurt die in `X-CSRF-TOKEN`. De API controleert token en rollen. Alleen de lokale Compose-configuratie staat HTTP-cookies toe.
- **De database leeft buiten de applicatie-images.** Lokaal blijft het benoemde volume bestaan wanneer containers worden vervangen. Op Azure blijft dezelfde beheerde database aangesloten bij elke release. EF Core beheert het schema via migraties.

## Bewijsstukken voor Brightspace

Leg de drie Compose-services, het lokale item vóór en na containervervanging, beide GitHub Actions-runs met commits, de zichtbare wijziging en het online item vóór en na publicatie vast. Neem de publieke URL, enkele representatieve Azure-screenshots en dit architectuurschema op in je inlever-pdf. Vul je eigen procesverantwoording aan in Boulder en houd je Azure-verbruik in de gaten tot het feedbackgesprek.
