from __future__ import annotations

from flask import Flask, Response, flash, redirect, render_template, request, url_for

from backup_monitor import SHEET_COLUMNS, __version__
from backup_monitor.config import load_settings, merge_settings, save_settings
from backup_monitor.runner import run_daily_check
from backup_monitor.scheduler_service import reschedule_from_settings, start_scheduler
from backup_monitor.sheets_client import sheets_configured
from backup_monitor.storage import export_csv_text, init_db, list_latest_rows, list_runs
from backup_monitor.alerts import smtp_configured


def create_app() -> Flask:
    app = Flask(__name__)
    app.secret_key = "backup-monitor-local-ui"
    init_db()

    @app.after_request
    def add_cors_headers(response):
        # Permite que abrir.html (file:// o http) consulte /health
        response.headers["Access-Control-Allow-Origin"] = "*"
        response.headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS"
        response.headers["Access-Control-Allow-Headers"] = "Content-Type"
        return response

    @app.context_processor
    def inject_globals():
        settings = load_settings()
        return {
            "app_version": __version__,
            "columns": SHEET_COLUMNS,
            "sheets_ready": sheets_configured(settings),
            "smtp_ready": smtp_configured(settings),
            "schedule_label": (
                f"{int(settings.get('schedule_hour', 7)):02d}:"
                f"{int(settings.get('schedule_minute', 0)):02d} "
                f"{settings.get('timezone', 'America/Bogota')}"
            ),
        }

    @app.get("/")
    def index():
        rows = list_latest_rows(100)
        runs = list_runs(20)
        return render_template("index.html", rows=rows, runs=runs)

    @app.post("/run")
    def run_now():
        result = run_daily_check()
        flash(
            f"Ejecución #{result['run_id']}: OK={result['ok_count']} "
            f"FALLOS={result['fail_count']} | Sheets: {result['sheets_status']} | "
            f"Alertas: {result['alert_status']}",
            "ok" if result["fail_count"] == 0 else "warn",
        )
        return redirect(url_for("index"))

    @app.get("/config")
    def config_page():
        return render_template("config.html", settings=load_settings())

    @app.post("/config")
    def config_save():
        current = load_settings()
        updates = {
            "timezone": request.form.get("timezone") or current.get("timezone"),
            "schedule_hour": int(request.form.get("schedule_hour") or 7),
            "schedule_minute": int(request.form.get("schedule_minute") or 0),
            "spreadsheet_id": request.form.get("spreadsheet_id") or current.get("spreadsheet_id"),
            "sheet_gid": request.form.get("sheet_gid") or current.get("sheet_gid"),
            "sheet_name": request.form.get("sheet_name") or "",
            "responsable_default": request.form.get("responsable_default")
            or current.get("responsable_default"),
            "min_size_bytes_default": int(
                request.form.get("min_size_bytes_default")
                or current.get("min_size_bytes_default")
                or 1048576
            ),
            "service_account_file": request.form.get("service_account_file") or "",
            "smtp": {
                "enabled": request.form.get("smtp_enabled") == "on",
                "host": request.form.get("smtp_host") or "",
                "port": int(request.form.get("smtp_port") or 587),
                "user": request.form.get("smtp_user") or "",
                "password": request.form.get("smtp_password")
                or (current.get("smtp") or {}).get("password")
                or "",
                "from_email": request.form.get("smtp_from") or "",
                "to_email": request.form.get("smtp_to") or "",
                "use_tls": request.form.get("smtp_tls") == "on",
            },
        }

        # Update targets from textarea JSON or keep existing
        targets_raw = request.form.get("targets_json", "").strip()
        if targets_raw:
            import json

            updates["targets"] = json.loads(targets_raw)

        merged = merge_settings(current, updates)
        save_settings(merged)
        msg = reschedule_from_settings()
        flash(f"Configuración guardada. {msg}", "ok")
        return redirect(url_for("config_page"))

    @app.get("/export.csv")
    def export_csv():
        return Response(
            export_csv_text(),
            mimetype="text/csv",
            headers={"Content-Disposition": "attachment; filename=checklist_backups.csv"},
        )

    @app.get("/health")
    def health():
        return {"status": "ok", "version": __version__}

    return app


def main() -> None:
    start_scheduler()
    settings = load_settings()
    web = settings.get("web") or {}
    host = web.get("host") or "127.0.0.1"
    port = int(web.get("port") or 8787)
    app = create_app()
    print(f"Backup Monitor v{__version__} → http://{host}:{port}")
    try:
        from waitress import serve

        serve(app, host=host, port=port, threads=4)
    except ImportError:
        app.run(host=host, port=port, debug=False, use_reloader=False)


if __name__ == "__main__":
    main()
