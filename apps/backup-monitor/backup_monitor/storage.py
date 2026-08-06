from __future__ import annotations

import json
import sqlite3
from datetime import datetime, timezone
from typing import Any

from backup_monitor import SHEET_COLUMNS
from backup_monitor.config import db_path


def _connect() -> sqlite3.Connection:
    conn = sqlite3.connect(db_path())
    conn.row_factory = sqlite3.Row
    return conn


def init_db() -> None:
    with _connect() as conn:
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS runs (
              id INTEGER PRIMARY KEY AUTOINCREMENT,
              started_at TEXT NOT NULL,
              finished_at TEXT,
              ok_count INTEGER DEFAULT 0,
              fail_count INTEGER DEFAULT 0,
              sheets_status TEXT,
              alert_status TEXT,
              notes TEXT
            )
            """
        )
        conn.execute(
            """
            CREATE TABLE IF NOT EXISTS checklist_rows (
              id INTEGER PRIMARY KEY AUTOINCREMENT,
              run_id INTEGER,
              fecha TEXT NOT NULL,
              base_datos TEXT NOT NULL,
              payload_json TEXT NOT NULL,
              estado TEXT NOT NULL,
              updated_at TEXT NOT NULL,
              UNIQUE(fecha, base_datos)
            )
            """
        )
        conn.commit()


def start_run() -> int:
    init_db()
    now = datetime.now(timezone.utc).isoformat()
    with _connect() as conn:
        cur = conn.execute("INSERT INTO runs (started_at) VALUES (?)", (now,))
        conn.commit()
        return int(cur.lastrowid)


def finish_run(
    run_id: int,
    ok_count: int,
    fail_count: int,
    sheets_status: str,
    alert_status: str,
    notes: str = "",
) -> None:
    now = datetime.now(timezone.utc).isoformat()
    with _connect() as conn:
        conn.execute(
            """
            UPDATE runs
            SET finished_at=?, ok_count=?, fail_count=?, sheets_status=?, alert_status=?, notes=?
            WHERE id=?
            """,
            (now, ok_count, fail_count, sheets_status, alert_status, notes, run_id),
        )
        conn.commit()


def upsert_rows(run_id: int, rows: list[dict[str, str]]) -> None:
    init_db()
    now = datetime.now(timezone.utc).isoformat()
    with _connect() as conn:
        for row in rows:
            conn.execute(
                """
                INSERT INTO checklist_rows (run_id, fecha, base_datos, payload_json, estado, updated_at)
                VALUES (?, ?, ?, ?, ?, ?)
                ON CONFLICT(fecha, base_datos) DO UPDATE SET
                  run_id=excluded.run_id,
                  payload_json=excluded.payload_json,
                  estado=excluded.estado,
                  updated_at=excluded.updated_at
                """,
                (
                    run_id,
                    row["Fecha"],
                    row["Base de Datos"],
                    json.dumps(row, ensure_ascii=False),
                    row["Estado"],
                    now,
                ),
            )
        conn.commit()


def list_latest_rows(limit: int = 200) -> list[dict[str, Any]]:
    init_db()
    with _connect() as conn:
        cur = conn.execute(
            """
            SELECT fecha, base_datos, payload_json, estado, updated_at
            FROM checklist_rows
            ORDER BY updated_at DESC
            LIMIT ?
            """,
            (limit,),
        )
        out = []
        for r in cur.fetchall():
            payload = json.loads(r["payload_json"])
            payload["_updated_at"] = r["updated_at"]
            out.append(payload)
        return out


def list_runs(limit: int = 50) -> list[dict[str, Any]]:
    init_db()
    with _connect() as conn:
        cur = conn.execute(
            """
            SELECT id, started_at, finished_at, ok_count, fail_count, sheets_status, alert_status, notes
            FROM runs
            ORDER BY id DESC
            LIMIT ?
            """,
            (limit,),
        )
        return [dict(r) for r in cur.fetchall()]


def export_csv_text() -> str:
    rows = list_latest_rows(limit=5000)
    lines = [",".join(SHEET_COLUMNS)]
    for row in rows:
        vals = []
        for col in SHEET_COLUMNS:
            v = str(row.get(col, "")).replace('"', '""')
            vals.append(f'"{v}"')
        lines.append(",".join(vals))
    return "\n".join(lines) + "\n"
