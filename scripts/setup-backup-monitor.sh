#!/usr/bin/env bash
# Instala dependencias y deja Backup Monitor 100% funcional.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
APP="$ROOT/apps/backup-monitor"
MODE="${1:-all}"
cd "$APP"

install_deps() {
  if ! command -v python3 >/dev/null; then
    echo "Instalando python3..."
    sudo apt-get update -qq
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq python3 python3-pip python3.12-venv
  fi
  if ! python3 -c "import ensurepip" 2>/dev/null; then
    sudo DEBIAN_FRONTEND=noninteractive apt-get install -y -qq python3.12-venv || true
  fi
  if [[ ! -x .venv/bin/python ]]; then
    python3 -m venv .venv
  fi
  .venv/bin/pip install -q --upgrade pip
  .venv/bin/pip install -q -r requirements.txt
  mkdir -p data
  [[ -f data/settings.json ]] || cp config/settings.json data/settings.json
  python3 - <<'PY'
import json
from pathlib import Path
p = Path('data/settings.json')
d = json.loads(p.read_text())
d.setdefault('web', {})['host'] = '0.0.0.0'
d['web']['port'] = 8787
p.write_text(json.dumps(d, ensure_ascii=False, indent=2) + '\n')
PY
  # Demo share (para validar end-to-end sin UNC real)
  .venv/bin/python "$ROOT/scripts/seed-demo-backups.py"
  echo "Ejecutando tests..."
  .venv/bin/python -m unittest discover -s tests -v
}

start_server() {
  export BACKUP_MONITOR_DATA="$APP/data"
  export BACKUP_MONITOR_SETTINGS="$APP/data/settings.json"
  export BACKUP_MONITOR_PATH_MIRROR="$APP/data/demo_share"
  mkdir -p data
  [[ -f data/settings.json ]] || cp config/settings.json data/settings.json
  [[ -d data/demo_share ]] || .venv/bin/python "$ROOT/scripts/seed-demo-backups.py"

  pkill -f 'python -m backup_monitor' 2>/dev/null || true
  if command -v fuser >/dev/null 2>&1; then
    fuser -k 8787/tcp 2>/dev/null || true
  fi
  sleep 1
  echo "Iniciando Backup Monitor en http://0.0.0.0:8787 ..."
  # Foreground for environment start scripts; background when run as all
  if [[ "$MODE" == "--start-only" ]]; then
    exec .venv/bin/python -m backup_monitor
  fi
  nohup .venv/bin/python -m backup_monitor >"$APP/data/server.log" 2>&1 &
  echo $! >"$APP/data/server.pid"
  sleep 2
  curl -sf "http://127.0.0.1:8787/health"
  echo
  echo "OK — app activa. PID=$(cat "$APP/data/server.pid")"
  echo "Abra http://127.0.0.1:8787"
}

case "$MODE" in
  --install-only) install_deps ;;
  --start-only) start_server ;;
  all|*) install_deps; start_server ;;
esac
