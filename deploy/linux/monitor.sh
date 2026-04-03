#!/usr/bin/env bash
set -euo pipefail

BASE_URL="${1:-http://localhost:5212}"

echo "Verificando home..."
HOME_STATUS=$(curl -s -o /dev/null -w "%{http_code}" "$BASE_URL/")

echo "Verificando health..."
HEALTH_STATUS=$(curl -s -o /dev/null -w "%{http_code}" "$BASE_URL/api/health")

echo "Verificando health db..."
HEALTH_DB_STATUS=$(curl -s -o /dev/null -w "%{http_code}" "$BASE_URL/api/health/db")

printf "HOME=%s HEALTH=%s HEALTH_DB=%s\n" "$HOME_STATUS" "$HEALTH_STATUS" "$HEALTH_DB_STATUS"

if [[ "$HOME_STATUS" != "200" || "$HEALTH_STATUS" != "200" || "$HEALTH_DB_STATUS" != "200" ]]; then
  echo "ALERTA: algum endpoint nao respondeu 200"
  exit 1
fi

echo "OK: monitoramento basico aprovado"
