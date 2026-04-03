#!/usr/bin/env bash
set -euo pipefail

# Uso:
# ./deploy/linux/setup-https-certbot.sh pecasexemplo.com admin@seudominio.com

DOMAIN="${1:-}"
EMAIL="${2:-}"
NGINX_TEMPLATE="./deploy/linux/nginx-sitepecaseletricas.conf"
NGINX_TARGET="/etc/nginx/sites-available/sitepecaseletricas"

if [[ -z "$DOMAIN" || -z "$EMAIL" ]]; then
  echo "Uso: $0 <dominio> <email>"
  exit 1
fi

echo "[1/6] Instalando certbot e plugin nginx..."
sudo apt update
sudo apt install -y certbot python3-certbot-nginx

echo "[2/6] Gerando configuracao nginx com dominio informado..."
TMP_FILE="/tmp/sitepecaseletricas-nginx.conf"
cp "$NGINX_TEMPLATE" "$TMP_FILE"
sed -i "s/pecasexemplo.com/$DOMAIN/g" "$TMP_FILE"
sed -i "s/www.pecasexemplo.com/www.$DOMAIN/g" "$TMP_FILE"

sudo cp "$TMP_FILE" "$NGINX_TARGET"
if [[ ! -L /etc/nginx/sites-enabled/sitepecaseletricas ]]; then
  sudo ln -s "$NGINX_TARGET" /etc/nginx/sites-enabled/sitepecaseletricas
fi

# Valida nginx antes de solicitar certificado.
sudo nginx -t
sudo systemctl reload nginx

echo "[3/6] Solicitando certificado Lets Encrypt..."
sudo certbot --nginx -d "$DOMAIN" -d "www.$DOMAIN" --non-interactive --agree-tos -m "$EMAIL" --redirect

echo "[4/6] Testando renovacao automatica..."
sudo certbot renew --dry-run

echo "[5/6] Recarregando nginx..."
sudo systemctl reload nginx

echo "[6/6] Concluido."
echo "Teste: https://$DOMAIN"
