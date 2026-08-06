from __future__ import annotations

from pathlib import Path
from typing import Any

from backup_monitor import SHEET_COLUMNS


class SheetsError(Exception):
    pass


def sheets_configured(settings: dict[str, Any]) -> bool:
    path = (settings.get("service_account_file") or "").strip()
    return bool(path and Path(path).exists() and settings.get("spreadsheet_id"))


def _build_service(service_account_file: str):
    try:
        from google.oauth2 import service_account
        from googleapiclient.discovery import build
    except ImportError as exc:
        raise SheetsError(
            "Faltan dependencias de Google. Ejecute install.bat / install.sh"
        ) from exc

    scopes = ["https://www.googleapis.com/auth/spreadsheets"]
    creds = service_account.Credentials.from_service_account_file(
        service_account_file, scopes=scopes
    )
    return build("sheets", "v4", credentials=creds, cache_discovery=False)


def resolve_sheet_title(service, spreadsheet_id: str, sheet_gid: str, sheet_name: str) -> str:
    if sheet_name and sheet_name.strip():
        return sheet_name.strip()
    meta = service.spreadsheets().get(
        spreadsheetId=spreadsheet_id, fields="sheets.properties"
    ).execute()
    for sheet in meta.get("sheets", []):
        props = sheet.get("properties", {})
        if str(props.get("sheetId")) == str(sheet_gid):
            return props.get("title")
    raise SheetsError(f"No se encontro hoja con gid={sheet_gid}")


def upsert_checklist(settings: dict[str, Any], rows: list[dict[str, str]]) -> str:
    if not sheets_configured(settings):
        return "OMITIDO: configure service_account_file y comparta el spreadsheet con la SA"

    sa = settings["service_account_file"]
    spreadsheet_id = settings["spreadsheet_id"]
    service = _build_service(sa)
    title = resolve_sheet_title(
        service,
        spreadsheet_id,
        str(settings.get("sheet_gid") or ""),
        settings.get("sheet_name") or "",
    )

    range_all = f"'{title}'!A:Q"
    existing = (
        service.spreadsheets()
        .values()
        .get(spreadsheetId=spreadsheet_id, range=range_all)
        .execute()
    )
    values = existing.get("values") or []
    index: dict[str, int] = {}
    for i, row in enumerate(values[1:], start=2):  # 1-based sheet rows; skip header
        if len(row) >= 2:
            index[f"{row[0]}|{row[1]}"] = i

    updates = []
    appends = []
    for row in rows:
        line = [row[col] for col in SHEET_COLUMNS]
        key = f"{row['Fecha']}|{row['Base de Datos']}"
        if key in index:
            row_num = index[key]
            updates.append({"range": f"'{title}'!A{row_num}:Q{row_num}", "values": [line]})
        else:
            appends.append(line)

    if updates:
        service.spreadsheets().values().batchUpdate(
            spreadsheetId=spreadsheet_id,
            body={"valueInputOption": "USER_ENTERED", "data": updates},
        ).execute()

    if appends:
        service.spreadsheets().values().append(
            spreadsheetId=spreadsheet_id,
            range=f"'{title}'!A:Q",
            valueInputOption="USER_ENTERED",
            insertDataOption="INSERT_ROWS",
            body={"values": appends},
        ).execute()

    return f"OK: update={len(updates)} append={len(appends)} sheet='{title}'"
