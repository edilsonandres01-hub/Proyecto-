from __future__ import annotations

import json
import os
import tempfile
import unittest
from datetime import date
from pathlib import Path

# Ensure imports work when running from apps/backup-monitor
import sys

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))

from backup_monitor import SHEET_COLUMNS
from backup_monitor.normalize import ProbeResult, build_row, month_folder, resolve_unc_path
from backup_monitor.scanner import probe_target
from backup_monitor.storage import init_db, list_latest_rows, start_run, upsert_rows


class NormalizeTests(unittest.TestCase):
    def setUp(self) -> None:
        self.settings = {
            "responsable_default": "Automatizacion Backups",
            "min_size_bytes_default": 1024,
            "empty_value_policy": {
                "missing_file_name": "NO_ENCONTRADO",
                "missing_size": "0 GB",
                "access_error_size": "FALLO - SIN_ACCESO",
                "restore_flag": "NO",
                "not_applicable": "N/A",
            },
        }
        self.target = {
            "base_datos": "Armonia",
            "servidor": "192.168.0.10\\armonia",
            "base_path": "\\\\192.168.0.24\\BK_Horus\\BK_Armonia",
            "month_style": "long_es",
            "backup_full": "SI",
            "backup_diferencial": "NO",
            "backup_logs": "NO",
            "hora_programacion": "02:00",
            "min_size_bytes": 1024,
        }
        self.day = date(2026, 8, 6)

    def test_month_folder_styles(self):
        self.assertEqual(month_folder(self.day, "short_es"), str(Path("2026") / "08_Ago"))
        self.assertEqual(month_folder(self.day, "long_es"), str(Path("2026") / "08_Agosto"))

    def test_row_ok_has_all_columns(self):
        probe = ProbeResult(
            access_ok=True,
            file_name="ArmoniaDiario20260806.bak",
            size_bytes=5_000_000,
            file_mtime=None,
        )
        row = build_row(self.settings, self.target, self.day, probe)
        self.assertEqual(list(row.keys()), SHEET_COLUMNS)
        self.assertEqual(row["Estado"], "OK")
        self.assertTrue(all(str(v).strip() for v in row.values()))

    def test_row_missing_file(self):
        row = build_row(self.settings, self.target, self.day, ProbeResult(access_ok=True))
        self.assertEqual(row["Estado"], "FALLO_AUSENTE")
        self.assertEqual(row["Archivo Generado"], "NO_ENCONTRADO")
        self.assertEqual(row["Validación Tamaño"], "0 GB")

    def test_row_access_error(self):
        row = build_row(
            self.settings,
            self.target,
            self.day,
            ProbeResult(access_ok=False, error="denied"),
        )
        self.assertEqual(row["Estado"], "FALLO_ACCESO")
        self.assertEqual(row["Validación Tamaño"], "FALLO - SIN_ACCESO")

    def test_row_small_size(self):
        probe = ProbeResult(access_ok=True, file_name="x.bak", size_bytes=10)
        row = build_row(self.settings, self.target, self.day, probe)
        self.assertEqual(row["Estado"], "FALLO_TAMANO")


class ScannerStorageTests(unittest.TestCase):
    def test_scanner_with_mirror_and_upsert(self):
        with tempfile.TemporaryDirectory() as tmp:
            tmp_path = Path(tmp)
            day = date(2026, 8, 6)
            # Mirror layout for UNC \\192.168.0.24\BK_Horus\BK_Dinamica\2026\08_Ago
            folder = (
                tmp_path
                / "192.168.0.24"
                / "BK_Horus"
                / "BK_Dinamica"
                / "2026"
                / "08_Ago"
            )
            folder.mkdir(parents=True)
            bak = folder / "DinamicaDiario20260806.bak"
            bak.write_bytes(b"x" * 2048)

            os.environ["BACKUP_MONITOR_PATH_MIRROR"] = str(tmp_path)
            os.environ["BACKUP_MONITOR_DATA"] = str(tmp_path / "data")
            (tmp_path / "data").mkdir()

            # reload config module paths by importing after env set
            import importlib
            import backup_monitor.config as cfg
            import backup_monitor.storage as storage

            importlib.reload(cfg)
            importlib.reload(storage)

            target = {
                "base_datos": "Dinamica",
                "base_path": "\\\\192.168.0.24\\BK_Horus\\BK_Dinamica",
                "month_style": "short_es",
                "file_glob": "*.bak",
                "servidor": "test",
                "backup_full": "SI",
                "backup_diferencial": "NO",
                "backup_logs": "NO",
                "hora_programacion": "02:00",
                "min_size_bytes": 100,
            }
            probe = probe_target(target, day=day)
            self.assertTrue(probe.access_ok)
            self.assertEqual(probe.file_name, "DinamicaDiario20260806.bak")

            settings = {
                "responsable_default": "QA",
                "empty_value_policy": {
                    "missing_file_name": "NO_ENCONTRADO",
                    "missing_size": "0 GB",
                    "access_error_size": "FALLO - SIN_ACCESO",
                    "restore_flag": "NO",
                    "not_applicable": "N/A",
                },
            }
            row = build_row(settings, target, day, probe)
            run_id = start_run()
            upsert_rows(run_id, [row])
            upsert_rows(run_id, [row])  # second time should update, not duplicate
            rows = list_latest_rows()
            self.assertEqual(len(rows), 1)
            self.assertEqual(rows[0]["Estado"], "OK")

            # cleanup env
            os.environ.pop("BACKUP_MONITOR_PATH_MIRROR", None)


class ResolvePathTests(unittest.TestCase):
    def test_resolve_unc(self):
        p = resolve_unc_path(
            "\\\\192.168.0.24\\BK_Horus\\BK_Armonia",
            date(2026, 8, 6),
            "long_es",
        )
        self.assertTrue(p.endswith("2026\\08_Agosto"))


if __name__ == "__main__":
    unittest.main()
