param(
    [string]$SiteName = "SitePecasEletricas",
    [string]$AppPoolName = "SitePecasEletricasPool",
    [string]$PublishPath = "C:\SitePecasEletricas\publish",
    [string]$PhysicalPath = "C:\inetpub\sitepecaseletricas",
    [int]$Port = 8080
)

# Script para publicar em IIS com custo baixo e setup automatizado.
# Executar como Administrador no PowerShell.

Import-Module WebAdministration

Write-Host "[1/7] Publicando app..."
& "C:\Program Files\dotnet\dotnet.exe" publish -c Release -o $PublishPath
if ($LASTEXITCODE -ne 0) {
    throw "Falha no dotnet publish."
}

Write-Host "[2/7] Criando pasta fisica..."
if (-not (Test-Path $PhysicalPath)) {
    New-Item -ItemType Directory -Path $PhysicalPath | Out-Null
}

Write-Host "[3/7] Copiando arquivos publicados..."
Copy-Item "$PublishPath\*" $PhysicalPath -Recurse -Force

Write-Host "[4/7] Criando/ajustando App Pool..."
if (-not (Test-Path "IIS:\AppPools\$AppPoolName")) {
    New-WebAppPool -Name $AppPoolName | Out-Null
}
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name managedRuntimeVersion -Value ""
Set-ItemProperty "IIS:\AppPools\$AppPoolName" -Name processModel.identityType -Value "ApplicationPoolIdentity"

Write-Host "[5/7] Criando/ajustando Site..."
if (-not (Test-Path "IIS:\Sites\$SiteName")) {
    New-Website -Name $SiteName -Port $Port -PhysicalPath $PhysicalPath -ApplicationPool $AppPoolName | Out-Null
} else {
    Set-ItemProperty "IIS:\Sites\$SiteName" -Name applicationPool -Value $AppPoolName
    Set-ItemProperty "IIS:\Sites\$SiteName" -Name physicalPath -Value $PhysicalPath
}

Write-Host "[6/7] Configurando ambiente de producao..."
$envFile = Join-Path $PhysicalPath "web.config"
if (Test-Path $envFile) {
    Write-Host "web.config encontrado no publish."
} else {
    Write-Host "Aviso: web.config nao encontrado. Verifique ASP.NET Core Hosting Bundle no servidor."
}

Write-Host "[7/7] Reiniciando site..."
Stop-Website -Name $SiteName -ErrorAction SilentlyContinue
Start-Website -Name $SiteName

Write-Host "Deploy IIS concluido."
Write-Host "URL: http://localhost:$Port"
Write-Host "Lembre de definir ASPNETCORE_ENVIRONMENT=Production e chave Admin__ApiKey no servidor."
