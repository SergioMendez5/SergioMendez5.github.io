# seed.ps1 — Maakt testgebruikers aan via de registratie-API
# Uitvoeren: .\seed.ps1 (terwijl de API draait op http://localhost:5242)

$baseUrl = "http://localhost:5242/api/auth"

$gebruikers = @(
    @{ Email = "gast@portfolio.nl";   Wachtwoord = "Wachtwoord1" },
    @{ Email = "editor@portfolio.nl"; Wachtwoord = "Wachtwoord1" },
    @{ Email = "admin@portfolio.nl";  Wachtwoord = "Wachtwoord1" }
)

foreach ($g in $gebruikers) {
    $body = @{ email = $g.Email; wachtwoord = $g.Wachtwoord } | ConvertTo-Json
    try {
        $response = Invoke-RestMethod -Uri "$baseUrl/register" -Method Post -Body $body -ContentType "application/json"
        Write-Host "Aangemaakt: $($g.Email) — $($response.bericht)"
    } catch {
        Write-Host "Fout of al aangemaakt: $($g.Email)"
    }
}

Write-Host ""
Write-Host "Stap 2: Ken Editor en Admin rollen toe via SQL Server..."
Write-Host "Voer dit uit in SQL Server Management Studio of sqlcmd:"
Write-Host ""
Write-Host "-- Editor"
Write-Host "INSERT INTO AspNetUserRoles (UserId, RoleId)"
Write-Host "SELECT u.Id, r.Id FROM AspNetUsers u, AspNetRoles r"
Write-Host "WHERE u.Email = 'editor@portfolio.nl' AND r.Name = 'Editor'"
Write-Host "AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles WHERE UserId = u.Id AND RoleId = r.Id);"
Write-Host ""
Write-Host "-- Admin"
Write-Host "INSERT INTO AspNetUserRoles (UserId, RoleId)"
Write-Host "SELECT u.Id, r.Id FROM AspNetUsers u, AspNetRoles r"
Write-Host "WHERE u.Email = 'admin@portfolio.nl' AND r.Name = 'Admin'"
Write-Host "AND NOT EXISTS (SELECT 1 FROM AspNetUserRoles WHERE UserId = u.Id AND RoleId = r.Id);"
