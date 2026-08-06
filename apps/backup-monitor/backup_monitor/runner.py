from __future__ import annotations

from datetime import date
from typing import Any

from backup_monitor.alerts import send_failure_alerts
from backup_monitor.config import load_settings
from backup_monitor.normalize import build_row
from backup_monitor.scanner import probe_target
from backup_monitor.sheets_client import SheetsError, upsert_checklist
from backup_monitor.storage import finish_run, start_run, upsert_rows


def run_daily_check(day: date | None = None, settings: dict[str, Any] | None = None) -> dict[str, Any]:
    settings = settings or load_settings()
    day = day or date.today()
    run_id = start_run()
    rows: list[dict[str, str]] = []
    errors: list[str] = []

    for target in settings.get("targets") or []:
        try:
            probe = probe_target(target, day=day)
            row = build_row(settings, target, day, probe)
            rows.append(row)
        except Exception as exc:  # noqa: BLE001 — isolate per-target failures
            errors.append(f"{target.get('base_datos')}: {exc}")

    upsert_rows(run_id, rows)
    ok_count = sum(1 for r in rows if r["Estado"] == "OK")
    fail_count = len(rows) - ok_count

    sheets_status = "OMITIDO"
    try:
        sheets_status = upsert_checklist(settings, rows)
    except SheetsError as exc:
        sheets_status = f"ERROR: {exc}"
    except Exception as exc:  # noqa: BLE001
        sheets_status = f"ERROR: {exc}"

    failed_rows = [r for r in rows if r["Estado"] != "OK"]
    try:
        alert_status = send_failure_alerts(settings, failed_rows)
    except Exception as exc:  # noqa: BLE001
        alert_status = f"ERROR: {exc}"

    notes = "; ".join(errors)
    finish_run(run_id, ok_count, fail_count, sheets_status, alert_status, notes)

    return {
        "run_id": run_id,
        "day": day.isoformat(),
        "rows": rows,
        "ok_count": ok_count,
        "fail_count": fail_count,
        "sheets_status": sheets_status,
        "alert_status": alert_status,
        "errors": errors,
    }
