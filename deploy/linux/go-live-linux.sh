#!/usr/bin/env bash
set -euo pipefail

# Go-live rapido em Linux com systemd + monitor + backup.
# Uso:
# ./deploy/linux/go-live-linux.sh "CHAVE_ADMIN_FORTE" [dominio] [email]

ADMIN_API_KEY="${1:-}"
DOMAIN="${2:-}"
EMAIL="${3:-}"

if [[ -z "$ADMIN_API_KEY" ]]; then
  echo "Uso: $0 <admin_api_key> [dominio] [email]"
  exit 1
fi

echo "[1/7] Publicando e reiniciando servico systemd..."
./deploy/linux/deploy-linux.sh

echo "[2/7] Definindo chave admin em runtime no unit file..."
sudo sed -i "s/^Environment=Admin__ApiKey=.*/Environment=Admin__ApiKey=$ADMIN_API_KEY/" /etc/systemd/system/sitepecaseletricas.service
sudo systemctl daemon-reload
sudo systemctl restart sitepecaseletricas

echo "[3/7] Monitoramento basico..."
./deploy/linux/monitor.sh http://localhost:5212

echo "[4/7] Backup inicial do banco..."
./deploy/linux/backup-sqlite.sh /opt/sitepecaseletricas/sitepecas.prod.db /opt/sitepecaseletricas/backups

echo "[5/7] Configurando backup diario no cron (03:30)..."
CRON_LINE="30 3 * * * /opt/sitepecaseletricas/deploy/linux/backup-sqlite.sh /opt/sitepecaseletricas/sitepecas.prod.db /opt/sitepecaseletricas/backups >> /var/log/sitepecas-backup.log 2>&1"
( crontab -l 2>/dev/null | grep -v "backup-sqlite.sh"; echo "$CRON_LINE" ) | crontab -

echo "[6/7] HTTPS opcional com certbot..."
if [[ -n "$DOMAIN" && -n "$EMAIL" ]]; then
  ./deploy/linux/setup-https-certbot.sh "$DOMAIN" "$EMAIL"
  echo "HTTPS configurado para: https://$DOMAIN"
else
  echo "Dominio/email nao informados. HTTPS pode ser configurado depois."
fi

echo "[7/7] Go-live Linux concluido"
echo "Teste local: curl http://localhost:5212/api/health"
