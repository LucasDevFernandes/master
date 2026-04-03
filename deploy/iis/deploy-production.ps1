#!/usr/bin/env pwsh
param(
    [string]$AdminApiKey = "GERE-CHAVE-FORTE-AQUI",
    [string]$JwtSecurityKey = "",
    [string]$SiteName = "SitePecasEletricas",
    [int]$TargetPort = 8080
)

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$projectPath = (Resolve-Path (Join-Path $scriptDir "..\..\")).Path
$projectFile = Join-Path $projectPath "SitePecasEletricas.csproj"
$publishDir = Join-Path $projectPath "bin\Release\net8.0\publish"

Write-Host "===============================================================" -ForegroundColor Cyan
Write-Host "DEPLOY PREPARACAO - SITEPECASELETRICAS" -ForegroundColor Cyan
Write-Host "===============================================================" -ForegroundColor Cyan
Write-Host "Projeto: $projectPath"
Write-Host "Publish: $publishDir"

if ([string]::IsNullOrWhiteSpace($JwtSecurityKey)) {
    $bytes = New-Object byte[] 32
    $rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
    $rng.GetBytes($bytes)
    $JwtSecurityKey = [Convert]::ToBase64String($bytes)
    Write-Host "JWT key gerada automaticamente." -ForegroundColor Yellow
}

if ([string]::IsNullOrWhiteSpace($AdminApiKey) -or $AdminApiKey.Length -lt 24 -or $AdminApiKey -eq "GERE-CHAVE-FORTE-AQUI") {
    throw "AdminApiKey invalida. Informe uma chave forte com 24+ caracteres."
}

if ([string]::IsNullOrWhiteSpace($JwtSecurityKey) -or $JwtSecurityKey.Length -lt 32) {
    throw "JwtSecurityKey invalida. Informe uma chave forte com 32+ caracteres."
}

Push-Location $projectPath
try {
    Write-Host "[1/3] Build Release" -ForegroundColor Green
    dotnet build $projectFile -c Release --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "Build falhou." }

    Write-Host "[2/3] Publish" -ForegroundColor Green
    if (Test-Path $publishDir) {
        Remove-Item $publishDir -Recurse -Force
    }
    dotnet publish $projectFile -c Release -o $publishDir --nologo -v minimal
    if ($LASTEXITCODE -ne 0) { throw "Publish falhou." }

    Write-Host "[3/3] Atualizar appsettings.Production.json" -ForegroundColor Green
    $prodSettings = Join-Path $publishDir "appsettings.Production.json"
    if (-not (Test-Path $prodSettings)) {
        throw "Arquivo de configuracao nao encontrado: $prodSettings"
    }

    $json = Get-Content $prodSettings -Raw | ConvertFrom-Json
    $json.Admin.ApiKey = $AdminApiKey
    $json.Jwt.SecurityKey = $JwtSecurityKey
    $json | ConvertTo-Json -Depth 20 | Set-Content $prodSettings -Encoding UTF8

    Write-Host "Deploy de staging preparado com sucesso." -ForegroundColor Green
    Write-Host "SiteName: $SiteName"
    Write-Host "TargetPort: $TargetPort"
    Write-Host "AdminKey(prefix): $($AdminApiKey.Substring(0, [Math]::Min(20, $AdminApiKey.Length)))..."
    Write-Host "JwtKey(prefix): $($JwtSecurityKey.Substring(0, [Math]::Min(20, $JwtSecurityKey.Length)))..."

    try {
        Import-Module WebAdministration -ErrorAction Stop
        Write-Host "Modulo IIS encontrado. Configure o site apontando para: $publishDir" -ForegroundColor Yellow
    }
    catch {
        Write-Host "Modulo IIS nao encontrado neste host. Publicacao local concluida." -ForegroundColor Yellow
    }
}
finally {
    Pop-Location
}
