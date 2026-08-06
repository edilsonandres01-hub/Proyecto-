from __future__ import annotations

import smtplib
from email.message import EmailMessage
from typing import Any


def smtp_configured(settings: dict[str, Any]) -> bool:
    smtp = settings.get("smtp") or {}
    return bool(
        smtp.get("enabled")
        and smtp.get("host")
        and smtp.get("from_email")
        and smtp.get("to_email")
    )


def send_failure_alerts(settings: dict[str, Any], failed_rows: list[dict[str, str]]) -> str:
    if not failed_rows:
        return "OK: sin fallos"
    if not smtp_configured(settings):
        return f"OMITIDO: SMTP no configurado ({len(failed_rows)} fallo(s) pendientes)"

    smtp = settings["smtp"]
    lines = []
    for row in failed_rows:
        lines.append(
            f"- {row['Base de Datos']} | {row['Estado']} | {row['Archivo Generado']} | "
            f"{row['Validación Tamaño']} | {row['Observaciones']}"
        )
    body = (
        "Fallos detectados en el seguimiento diario de backups:\n\n"
        + "\n".join(lines)
        + "\n"
    )
    msg = EmailMessage()
    msg["Subject"] = f"[Backup FALLO] {len(failed_rows)} base(s) — seguimiento diario"
    msg["From"] = smtp["from_email"]
    msg["To"] = smtp["to_email"]
    msg.set_content(body)

    if smtp.get("use_tls", True):
        with smtplib.SMTP(smtp["host"], int(smtp.get("port") or 587), timeout=30) as server:
            server.starttls()
            if smtp.get("user"):
                server.login(smtp["user"], smtp.get("password") or "")
            server.send_message(msg)
    else:
        with smtplib.SMTP(smtp["host"], int(smtp.get("port") or 25), timeout=30) as server:
            if smtp.get("user"):
                server.login(smtp["user"], smtp.get("password") or "")
            server.send_message(msg)

    return f"OK: correo enviado a {smtp['to_email']}"
