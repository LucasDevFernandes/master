#!/usr/bin/env bash
set -euo pipefail

DB_PATH="${1:-/opt/sitepecaseletricas/sitepecas.prod.db}"
BACKUP_DIR="${2:-/opt/sitepecaseletricas/backups}"
TIMESTAMP=$(date +%Y%m%d_%H%M%S)

mkdir -p "$BACKUP_DIR"

if [[ ! -f "$DB_PATH" ]]; then
  echo "Banco nao encontrado em: $DB_PATH"
  exit 1
fi

cp "$DB_PATH" "$BACKUP_DIR/sitepecas_$TIMESTAMP.db"

# Mantem somente os 7 backups mais recentes para economizar disco.
ls -1t "$BACKUP_DIR"/sitepecas_*.db | tail -n +8 | xargs -r rm -f

echo "Backup concluido: $BACKUP_DIR/sitepecas_$TIMESTAMP.db"
