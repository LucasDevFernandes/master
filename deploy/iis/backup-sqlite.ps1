param(
    [string]$DbPath = "C:\inetpub\sitepecaseletricas\sitepecas.prod.db",
    [string]$BackupDir = "C:\inetpub\sitepecaseletricas\backups"
)

# Backup simples do SQLite para reduzir risco de perda.

if (-not (Test-Path $DbPath)) {
    throw "Banco nao encontrado em: $DbPath"
}

if (-not (Test-Path $BackupDir)) {
    New-Item -ItemType Directory -Path $BackupDir | Out-Null
}

$timestamp = Get-Date -Format "yyyyMMdd_HHmmss"
$target = Join-Path $BackupDir "sitepecas_$timestamp.db"

Copy-Item $DbPath $target -Force

# Mantem apenas os 7 backups mais recentes.
Get-ChildItem -Path $BackupDir -Filter "sitepecas_*.db" |
    Sort-Object LastWriteTime -Descending |
    Select-Object -Skip 7 |
    Remove-Item -Force

Write-Output "Backup concluido: $target"
