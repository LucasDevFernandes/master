#!/usr/bin/env bash
set -euo pipefail

APP_NAME="sitepecaseletricas"
APP_DIR="/opt/$APP_NAME"
PUBLISH_DIR="./publish"
SERVICE_FILE="./deploy/linux/sitepecaseletricas.service"

echo "[1/7] Publicando app..."
dotnet publish -c Release -o "$PUBLISH_DIR"

echo "[2/7] Criando diretorio da aplicacao..."
sudo mkdir -p "$APP_DIR"

echo "[3/7] Copiando arquivos..."
sudo cp -R "$PUBLISH_DIR"/* "$APP_DIR"/

echo "[4/7] Ajustando permissoes..."
sudo chown -R $USER:$USER "$APP_DIR"

echo "[5/7] Instalando unit do systemd..."
sudo cp "$SERVICE_FILE" /etc/systemd/system/sitepecaseletricas.service

echo "[6/7] Recarregando e reiniciando servico..."
sudo systemctl daemon-reload
sudo systemctl enable sitepecaseletricas
sudo systemctl restart sitepecaseletricas

echo "[7/7] Status do servico..."
sudo systemctl --no-pager --full status sitepecaseletricas || true

echo "Deploy Linux concluido."
echo "Teste local: curl http://localhost:5212/"
