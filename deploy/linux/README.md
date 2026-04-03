# Deploy em VPS Linux (systemd)

## Requisitos

1. Ubuntu/Debian com .NET 8 instalado.
2. Usuario com permissao sudo.
3. Projeto clonado no servidor.

## Comando rapido

```bash
cd /caminho/do/projeto
chmod +x ./deploy/linux/deploy-linux.sh
./deploy/linux/deploy-linux.sh
```

## Arquivo de servico

1. Arquivo usado: ./deploy/linux/sitepecaseletricas.service
2. Porta padrao: 5212
3. Ambiente: Production

## Pos deploy

1. Ver logs: sudo journalctl -u sitepecaseletricas -f
2. Testar home: curl http://localhost:5212/
3. Configurar Nginx como reverse proxy para HTTPS com o template `deploy/linux/nginx-sitepecaseletricas.conf`
4. Trocar Admin__ApiKey por chave forte

## Setup HTTPS com Certbot (automatico)

```bash
chmod +x ./deploy/linux/setup-https-certbot.sh
./deploy/linux/setup-https-certbot.sh seudominio.com seu-email@dominio.com
```

## Ativar Nginx HTTPS (template pronto)

```bash
sudo cp ./deploy/linux/nginx-sitepecaseletricas.conf /etc/nginx/sites-available/sitepecaseletricas
sudo ln -s /etc/nginx/sites-available/sitepecaseletricas /etc/nginx/sites-enabled/sitepecaseletricas
sudo nginx -t
sudo systemctl reload nginx
```

Antes de aplicar, ajuste no template:

1. server_name com seu dominio real
2. caminhos dos certificados SSL

## Monitoramento basico

```bash
chmod +x ./deploy/linux/monitor.sh
./deploy/linux/monitor.sh http://localhost:5212
```

## Backup diario do SQLite

```bash
chmod +x ./deploy/linux/backup-sqlite.sh
./deploy/linux/backup-sqlite.sh /opt/sitepecaseletricas/sitepecas.prod.db /opt/sitepecaseletricas/backups
```

Exemplo de agendamento diario (cron, 03:30):

```bash
crontab -e
30 3 * * * /opt/sitepecaseletricas/deploy/linux/backup-sqlite.sh /opt/sitepecaseletricas/sitepecas.prod.db /opt/sitepecaseletricas/backups >> /var/log/sitepecas-backup.log 2>&1
```
