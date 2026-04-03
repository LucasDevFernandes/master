# Deploy em IIS (Windows)

## Requisitos

1. IIS habilitado no Windows Server.
2. ASP.NET Core Hosting Bundle instalado.
3. PowerShell executado como Administrador.

## Comando rapido

```powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\deploy-iis.ps1 -Port 8080
```

## Parametros uteis

1. -SiteName nome do site no IIS.
2. -AppPoolName nome do application pool.
3. -PublishPath pasta temporaria de publish.
4. -PhysicalPath pasta final servida pelo IIS.
5. -Port porta HTTP local.

## Pos deploy

1. Testar home em http://localhost:8080/
2. Testar busca em /api/parts/search
3. Configurar HTTPS no binding do IIS
4. Definir chave forte em Admin__ApiKey

## Monitoramento basico

```powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\monitor.ps1 -BaseUrl "http://localhost:8080"
```

## Backup diario do SQLite

```powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\backup-sqlite.ps1 -DbPath "C:\inetpub\sitepecaseletricas\sitepecas.prod.db" -BackupDir "C:\inetpub\sitepecaseletricas\backups"
```

Exemplo de agendamento diario (Task Scheduler):

1. Abrir Agendador de Tarefas.
2. Criar tarefa basica diaria (03:30).
3. Programa/script: powershell.exe
4. Argumentos: -ExecutionPolicy Bypass -File "C:\SitePecasEletricas\deploy\iis\backup-sqlite.ps1"
