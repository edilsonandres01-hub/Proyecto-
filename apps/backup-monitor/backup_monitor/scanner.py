from __future__ import annotations

import fnmatch
import os
from datetime import date, datetime
from pathlib import Path

from backup_monitor.normalize import ProbeResult, resolve_unc_path


def _to_path(unc_or_path: str) -> Path:
    # On Windows, Path handles UNC. On Linux/Mac, allow file:// or local mirrors via env.
    mirror_root = os.environ.get("BACKUP_MONITOR_PATH_MIRROR", "").strip()
    if mirror_root:
        # Map \\server\share\rest -> mirror_root/server/share/rest
        cleaned = unc_or_path.replace("\\\\", "").replace("\\", "/")
        return Path(mirror_root) / cleaned
    return Path(unc_or_path)


def probe_target(target: dict, day: date | None = None) -> ProbeResult:
    day = day or date.today()
    resolved = resolve_unc_path(target["base_path"], day, target.get("month_style", "short_es"))
    path = _to_path(resolved)
    glob_pat = target.get("file_glob") or "*.bak"
    day_token = day.strftime("%Y%m%d")

    try:
        if not path.exists():
            # Distinguish missing folder vs no access when possible
            parent = path.parent
            if not parent.exists():
                return ProbeResult(access_ok=False, error=f"Ruta inaccesible o inexistente: {resolved}")
            return ProbeResult(access_ok=True, file_name=None)
        if not path.is_dir():
            return ProbeResult(access_ok=False, error=f"La ruta no es un directorio: {resolved}")

        files = [p for p in path.iterdir() if p.is_file() and fnmatch.fnmatch(p.name, glob_pat)]
    except OSError as exc:
        return ProbeResult(access_ok=False, error=f"Error de acceso a red: {exc}")

    by_name = [
        p
        for p in files
        if day_token in p.name or f"Diario{day_token}" in p.name
    ]
    if by_name:
        candidates = by_name
    else:
        candidates = []
        for p in files:
            try:
                st = p.stat()
            except OSError:
                continue
            mtime = datetime.fromtimestamp(st.st_mtime)
            ctime = datetime.fromtimestamp(getattr(st, "st_ctime", st.st_mtime))
            if mtime.date() == day or ctime.date() == day:
                candidates.append(p)

    if not candidates:
        return ProbeResult(access_ok=True, file_name=None)

    chosen = max(candidates, key=lambda p: p.stat().st_size)
    st = chosen.stat()
    return ProbeResult(
        access_ok=True,
        file_name=chosen.name,
        size_bytes=int(st.st_size),
        file_mtime=datetime.fromtimestamp(st.st_mtime),
    )
