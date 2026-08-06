#!/usr/bin/env python3
"""Crea archivos .bak de demo bajo data/demo_share para pruebas end-to-end."""
from __future__ import annotations

from datetime import date
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MIRROR = ROOT / "apps" / "backup-monitor" / "data" / "demo_share"

MONTHS_SHORT = {
    1: "Ene", 2: "Feb", 3: "Mar", 4: "Abr", 5: "May", 6: "Jun",
    7: "Jul", 8: "Ago", 9: "Sep", 10: "Oct", 11: "Nov", 12: "Dic",
}
MONTHS_LONG = {
    1: "Enero", 2: "Febrero", 3: "Marzo", 4: "Abril", 5: "Mayo", 6: "Junio",
    7: "Julio", 8: "Agosto", 9: "Septiembre", 10: "Octubre", 11: "Noviembre", 12: "Diciembre",
}


def main() -> None:
    day = date.today()
    mm = f"{day.month:02d}"
    short = f"{day.year}/{mm}_{MONTHS_SHORT[day.month]}"
    long = f"{day.year}/{mm}_{MONTHS_LONG[day.month]}"
    token = day.strftime("%Y%m%d")
    targets = [
        ("192.168.0.24/BK_Horus/CLIENTES_HORUS/SUMIMEDICAL/BK_SumimedicalHorus", short, "SumimedicalHorus"),
        ("192.168.0.24/BK_Horus/BK_Dinamica", short, "Dinamica"),
        ("192.168.0.24/BK_Horus/BK_Ferro_FPS", short, "FerroFPS"),
        ("192.168.0.24/BK_Horus/BK_Armonia", long, "Armonia"),
        ("192.168.0.24/BK_Horus/CLIENTES_HORUS/MEDICINA_INTEGRAL/BK_Medicinaintegral", long, "MedicinaIntegral"),
        ("192.168.0.24/BK_Horus/CLIENTES_HORUS/ECOIMAGEN/BK_Ecoimagen", long, "Ecoimagen"),
    ]
    for base, month, name in targets:
        folder = MIRROR / base / month
        folder.mkdir(parents=True, exist_ok=True)
        path = folder / f"{name}Diario{token}.bak"
        if not path.exists() or path.stat().st_size < 1024 * 1024:
            path.write_bytes(b"0" * (2 * 1024 * 1024))
        print(f"OK {path}")


if __name__ == "__main__":
    main()
