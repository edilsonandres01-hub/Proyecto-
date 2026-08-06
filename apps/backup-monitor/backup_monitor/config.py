from __future__ import annotations

import json
import os
from copy import deepcopy
from pathlib import Path
from typing import Any

APP_ROOT = Path(__file__).resolve().parent.parent
DEFAULT_SETTINGS = APP_ROOT / "config" / "settings.json"
DATA_DIR = Path(os.environ.get("BACKUP_MONITOR_DATA", str(APP_ROOT / "data")))
SETTINGS_PATH = Path(os.environ.get("BACKUP_MONITOR_SETTINGS", str(DATA_DIR / "settings.json")))


def ensure_runtime_files() -> Path:
    DATA_DIR.mkdir(parents=True, exist_ok=True)
    if not SETTINGS_PATH.exists():
        SETTINGS_PATH.write_text(DEFAULT_SETTINGS.read_text(encoding="utf-8"), encoding="utf-8")
    return SETTINGS_PATH


def load_settings() -> dict[str, Any]:
    ensure_runtime_files()
    with SETTINGS_PATH.open(encoding="utf-8") as fh:
        return json.load(fh)


def save_settings(settings: dict[str, Any]) -> None:
    ensure_runtime_files()
    tmp = SETTINGS_PATH.with_suffix(".tmp")
    with tmp.open("w", encoding="utf-8") as fh:
        json.dump(settings, fh, ensure_ascii=False, indent=2)
        fh.write("\n")
    tmp.replace(SETTINGS_PATH)


def db_path() -> Path:
    ensure_runtime_files()
    return DATA_DIR / "backup_monitor.db"


def merge_settings(current: dict[str, Any], updates: dict[str, Any]) -> dict[str, Any]:
    merged = deepcopy(current)
    for key, value in updates.items():
        if isinstance(value, dict) and isinstance(merged.get(key), dict):
            merged[key] = {**merged[key], **value}
        else:
            merged[key] = value
    return merged
