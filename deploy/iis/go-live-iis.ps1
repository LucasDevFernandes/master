param(
    [string]$AdminApiKey,
    [string]$SiteName = "SitePecasEletricas",
    [string]$AppPoolName = "SitePecasEletricasPool",
    [string]$PublishPath = "C:\SitePecasEletricas\publish",
    [string]$PhysicalPath = "C:\inetpub\sitepecaseletricas",
    [int]$Port = 8080
)

# Go-live rapido no IIS.
# Executar como Administrador.

if ([string]::IsNullOrWhiteSpace($AdminApiKey)) {
    throw "Informe -AdminApiKey com uma chave forte."
}

Write-Host "[1/6] Definindo variaveis de ambiente em nivel de maquina..."
[System.Environment]::SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Production", "Machine")
[System.Environment]::SetEnvironmentVariable("Admin__ApiKey", $AdminApiKey, "Machine")

Write-Host "[2/6] Executando deploy no IIS..."
& "$PSScriptRoot\deploy-iis.ps1" `
    -SiteName $SiteName `
    -AppPoolName $AppPoolName `
    -PublishPath $PublishPath `
    -PhysicalPath $PhysicalPath `
    -Port $Port

if ($LASTEXITCODE -ne 0) {
    throw "Falha no deploy-iis.ps1"
}

Write-Host "[3/6] Testando monitoramento basico..."
& "$PSScriptRoot\monitor.ps1" -BaseUrl "http://localhost:$Port"

Write-Host "[4/6] Executando backup inicial do SQLite..."
$prodDbPath = Join-Path $PhysicalPath "sitepecas.prod.db"
$backupDir = Join-Path $PhysicalPath "backups"
& "$PSScriptRoot\backup-sqlite.ps1" -DbPath $prodDbPath -BackupDir $backupDir

Write-Host "[5/6] Checklist de SSL"
Write-Host "Siga o guia: deploy/iis/SSL-CHECKLIST.md"

Write-Host "[6/6] Go-live IIS concluido"
Write-Host "URL local: http://localhost:$Port"
Write-Host "Proximo passo: configurar HTTPS e testar dominio final"
