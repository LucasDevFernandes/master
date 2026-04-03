param(
    [string]$BaseUrl = "http://localhost:8080"
)

# Monitoramento simples por status code para operacao de baixo custo.

function Get-StatusCode {
    param([string]$Url)

    try {
        $response = Invoke-WebRequest -Uri $Url -UseBasicParsing -TimeoutSec 8
        return [int]$response.StatusCode
    }
    catch {
        return 0
    }
}

$rootStatusCode = Get-StatusCode "$BaseUrl/"
$apiHealthStatusCode = Get-StatusCode "$BaseUrl/api/health"
$apiHealthDbStatusCode = Get-StatusCode "$BaseUrl/api/health/db"

Write-Output "ROOT=$rootStatusCode API_HEALTH=$apiHealthStatusCode API_HEALTH_DB=$apiHealthDbStatusCode"

if ($rootStatusCode -ne 200 -or $apiHealthStatusCode -ne 200 -or $apiHealthDbStatusCode -ne 200) {
    Write-Error "ALERTA: algum endpoint nao respondeu 200"
    exit 1
}

Write-Output "OK: monitoramento basico aprovado"
