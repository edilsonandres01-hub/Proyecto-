from __future__ import annotations

import calendar
from dataclasses import dataclass
from datetime import date, datetime
from pathlib import Path
from typing import Any

from backup_monitor import SHEET_COLUMNS

MONTHS_SHORT_ES = {
    1: "Ene",
    2: "Feb",
    3: "Mar",
    4: "Abr",
    5: "May",
    6: "Jun",
    7: "Jul",
    8: "Ago",
    9: "Sep",
    10: "Oct",
    11: "Nov",
    12: "Dic",
}

MONTHS_LONG_ES = {
    1: "Enero",
    2: "Febrero",
    3: "Marzo",
    4: "Abril",
    5: "Mayo",
    6: "Junio",
    7: "Julio",
    8: "Agosto",
    9: "Septiembre",
    10: "Octubre",
    11: "Noviembre",
    12: "Diciembre",
}


def month_folder(day: date, style: str) -> str:
    mm = f"{day.month:02d}"
    if style == "long_es":
        label = MONTHS_LONG_ES[day.month]
    else:
        label = MONTHS_SHORT_ES[day.month]
    return str(Path(str(day.year)) / f"{mm}_{label}")


def format_size(num_bytes: int) -> str:
    if num_bytes < 0:
        return "0 GB"
    if num_bytes >= 1024**3:
        return f"{num_bytes / (1024**3):.2f} GB"
    if num_bytes >= 1024**2:
        return f"{num_bytes / (1024**2):.2f} MB"
    if num_bytes >= 1024:
        return f"{num_bytes / 1024:.2f} KB"
    return f"{num_bytes} B"


def sheet_date(day: date) -> str:
    return f"{day.day}/{day.month}/{day.year}"


def resolve_unc_path(base_path: str, day: date, month_style: str) -> str:
    base = base_path.rstrip("\\/")
    rel = month_folder(day, month_style)
    # Keep Windows UNC style for display/storage even on non-Windows
    rel_unc = str(rel).replace("/", "\\")
    return f"{base}\\{rel_unc}"


@dataclass
class ProbeResult:
    access_ok: bool
    file_name: str | None = None
    size_bytes: int | None = None
    file_mtime: datetime | None = None
    error: str | None = None


def assert_complete_row(row: dict[str, Any]) -> dict[str, str]:
    out: dict[str, str] = {}
    for col in SHEET_COLUMNS:
        if col not in row or row[col] is None or str(row[col]).strip() == "":
            raise ValueError(f"Campo vacio no permitido: {col}")
        out[col] = str(row[col])
    return out


def build_row(
    settings: dict[str, Any],
    target: dict[str, Any],
    day: date,
    probe: ProbeResult,
) -> dict[str, str]:
    policy = settings["empty_value_policy"]
    min_size = int(target.get("min_size_bytes") or settings.get("min_size_bytes_default") or 0)
    resolved = resolve_unc_path(target["base_path"], day, target.get("month_style", "short_es"))

    row: dict[str, Any] = {
        "Fecha": sheet_date(day),
        "Base de Datos": target["base_datos"],
        "Servidor": target.get("servidor") or "N/A",
        "Backup Full (Sí/No)": target.get("backup_full") or "NO",
        "Backup Diferencial (Sí/No)": target.get("backup_diferencial") or "NO",
        "Backup Logs (Sí/No)": target.get("backup_logs") or "NO",
        "Ruta Almacenamiento": resolved,
        "Archivo Generado": policy["missing_file_name"],
        "Validación Tamaño": policy["missing_size"],
        "Hora Programación": target.get("hora_programacion") or "00:00",
        "Prueba Restauración (Sí/No)": policy["restore_flag"],
        "Servidor Restauración": policy["not_applicable"],
        "Resultado Restauración": policy["not_applicable"],
        "DBCC CHECKDB": policy["not_applicable"],
        "Observaciones": "Pendiente",
        "Responsable": settings.get("responsable_default") or "Automatizacion Backups",
        "Estado": "FALLO_AUSENTE",
    }

    if not probe.access_ok:
        row["Archivo Generado"] = policy["missing_file_name"]
        row["Validación Tamaño"] = policy["access_error_size"]
        row["Estado"] = "FALLO_ACCESO"
        row["Observaciones"] = probe.error or "No fue posible acceder a la ruta de red"
    elif not probe.file_name:
        row["Archivo Generado"] = policy["missing_file_name"]
        row["Validación Tamaño"] = policy["missing_size"]
        row["Estado"] = "FALLO_AUSENTE"
        row["Observaciones"] = "Archivo de backup del dia no encontrado en la ruta"
    else:
        size_bytes = int(probe.size_bytes or 0)
        hora = (probe.file_mtime or datetime.now()).strftime("%H:%M:%S")
        row["Archivo Generado"] = probe.file_name
        row["Validación Tamaño"] = format_size(size_bytes)
        if size_bytes < min_size:
            row["Estado"] = "FALLO_TAMANO"
            row["Observaciones"] = (
                f"Tamano por debajo del umbral configurado ({min_size} bytes). "
                f"Hora archivo: {hora}"
            )
        else:
            row["Estado"] = "OK"
            row["Observaciones"] = f"Backup validado automaticamente. Hora archivo: {hora}"

    return assert_complete_row(row)


def current_month_names() -> tuple[str, str]:
    """Helper for tests/docs."""
    today = date.today()
    return MONTHS_SHORT_ES[today.month], MONTHS_LONG_ES[today.month]


# silence unused import warning for calendar in some linters
_ = calendar
