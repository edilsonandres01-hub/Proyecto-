#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"
if [[ ! -x .venv/bin/python ]]; then
  echo "Primero ejecute ./install.sh"
  exit 1
fi
export BACKUP_MONITOR_DATA="$(pwd)/data"
export BACKUP_MONITOR_SETTINGS="$(pwd)/data/settings.json"
exec .venv/bin/python -c "from backup_monitor.runner import run_daily_check; import json; print(json.dumps(run_daily_check(), ensure_ascii=False, indent=2, default=str))"
