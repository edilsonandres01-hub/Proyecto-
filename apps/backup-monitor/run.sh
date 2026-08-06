#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

if [[ ! -x .venv/bin/python ]]; then
  echo "Primero ejecute ./install.sh"
  exit 1
fi

export BACKUP_MONITOR_DATA="$(pwd)/data"
export BACKUP_MONITOR_SETTINGS="$(pwd)/data/settings.json"

# Opcional: mapear UNC a carpetas locales montadas
# export BACKUP_MONITOR_PATH_MIRROR="/mnt/bk_horus_mirror"

echo "Iniciando Backup Monitor en http://127.0.0.1:8787"
exec .venv/bin/python -m backup_monitor
