# Go-live em 15 minutos

Este guia resume a ordem exata para colocar o projeto no ar rapidamente.

## Opcao A: Windows IIS

1. Abrir PowerShell como Administrador.
2. Ir para a pasta do projeto.
3. Rodar comando unico:

powershell
Set-Location C:\SitePecasEletricas
.\deploy\iis\go-live-iis.ps1 -AdminApiKey "SUA_CHAVE_FORTE_AQUI" -Port 8080

4. Abrir no navegador:

1. http://localhost:8080/
2. http://localhost:8080/api/health
3. http://localhost:8080/api/health/db

5. Executar SSL no IIS conforme:

1. deploy/iis/SSL-CHECKLIST.md

## Opcao B: Linux VPS

1. Entrar no servidor e ir para a pasta do projeto.
2. Dar permissao de execucao:

bash
chmod +x ./deploy/linux/go-live-linux.sh ./deploy/linux/deploy-linux.sh ./deploy/linux/monitor.sh ./deploy/linux/backup-sqlite.sh ./deploy/linux/setup-https-certbot.sh

3. Rodar comando unico sem HTTPS imediato:

bash
./deploy/linux/go-live-linux.sh "SUA_CHAVE_FORTE_AQUI"

4. Rodar comando unico com HTTPS imediato:

bash
./deploy/linux/go-live-linux.sh "SUA_CHAVE_FORTE_AQUI" seudominio.com seu-email@dominio.com

5. Validar:

1. curl http://localhost:5212/api/health
2. curl http://localhost:5212/api/health/db
3. se HTTPS ativo, abrir https://seudominio.com

## Checklist final rapido

1. Chave admin trocada por valor forte.
2. Health endpoints respondendo 200.
3. Backup diario configurado.
4. HTTPS ativo no dominio publico.
5. Endpoint admin testado com header X-Admin-Key.
