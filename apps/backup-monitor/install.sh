#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")"

if ! command -v python3 >/dev/null 2>&1; then
  echo "ERROR: se requiere python3 (3.10+)"
  exit 1
fi

if [[ ! -x .venv/bin/python ]]; then
  echo "Creando entorno virtual..."
  python3 -m venv .venv
fi

# shellcheck disable=SC1091
source .venv/bin/activate
python -m pip install --upgrade pip
pip install -r requirements.txt

mkdir -p data
if [[ ! -f data/settings.json ]]; then
  cp config/settings.json data/settings.json
fi

echo
echo "Instalacion completa. Ejecute ./run.sh"
