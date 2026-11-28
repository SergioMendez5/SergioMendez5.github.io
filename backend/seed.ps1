# Run in PowerShell while the local API is running.
$ErrorActionPreference = 'Stop'
foreach ($email in 'gast@portfolio.nl', 'editor@portfolio.nl', 'admin@portfolio.nl') {
    $securePassword = Read-Host "Kies een lokaal wachtwoord voor $email" -AsSecureString
    try {
        $body = @{
            email = $email
            wachtwoord = [System.Net.NetworkCredential]::new('', $securePassword).Password
        } | ConvertTo-Json -Compress

        Invoke-RestMethod -Uri 'http://localhost:5242/api/auth/register' -Method Post `
            -Body $body -ContentType 'application/json' | Out-Null
        Write-Host "Geregistreerd: $email"
    } finally {
        $body = $null
        $securePassword.Dispose()
    }
}

Write-Host 'Ken hierna de rollen toe met seed-rollen.sql en log opnieuw in.'