# Backup Monitor — aplicación desplegable

Aplicación **100% funcional** para seguimiento diario de backups en rutas UNC y registro en el checklist de Google Sheets (17 columnas).

## Qué hace

1. Se ejecuta sola cada día a la hora configurada (default **07:00 America/Bogota**).
2. Revisa las 6 rutas de `\\192.168.0.24\BK_Horus\...`.
3. Escribe **siempre las 17 columnas** sin campos vacíos.
4. Evita duplicados con clave **Fecha + Base de Datos** (update si ya existe).
5. Sincroniza a Google Sheets si hay Service Account.
6. Envía alertas SMTP si hay fallos y SMTP está habilitado.
7. Guarda historial local (SQLite) y permite exportar CSV.

## Requisitos

- Windows 10/11 o Linux/macOS
- Python **3.10+**
- Acceso de red a `\\192.168.0.24` (en Windows nativo; en Linux monte el share o use `BACKUP_MONITOR_PATH_MIRROR`)

## Instalación (cualquier PC)

### Windows

1. Copie la carpeta `apps/backup-monitor` al PC (ej. `C:\Apps\backup-monitor`).
2. Doble clic en **`install.bat`**.
3. Doble clic en **`run.bat`**.
4. Abra http://127.0.0.1:8787

### Linux / macOS

```bash
cd apps/backup-monitor
chmod +x install.sh run.sh
./install.sh
./run.sh
```

Abra http://127.0.0.1:8787

## Primer uso

1. En **Configuración**, complete:
   - `servidor` por cada BD (JSON de targets)
   - Ruta al JSON de **Google Service Account**
   - SMTP (opcional pero recomendado)
2. Comparta el spreadsheet  
   `https://docs.google.com/spreadsheets/d/1womPWQUwGNNUG8wAKuC8cBZytjKE7xz74hVDQVfOEyE`  
   como **Editor** con el email de la service account.
3. Pulse **Ejecutar ahora** en el panel.
4. Deje `run.bat` / `run.sh` corriendo (o cree un servicio/tarea que lo inicie al arrancar Windows).

## Estructura del checklist (no se modifica)

`Fecha | Base de Datos | Servidor | Backup Full | Backup Diferencial | Backup Logs | Ruta Almacenamiento | Archivo Generado | Validación Tamaño | Hora Programación | Prueba Restauración | Servidor Restauración | Resultado Restauración | DBCC CHECKDB | Observaciones | Responsable | Estado`

## Linux y rutas UNC

Si el PC no es Windows, monte el share y defina:

```bash
export BACKUP_MONITOR_PATH_MIRROR=/mnt
# entonces \\192.168.0.24\BK_Horus\... se busca en /mnt/192.168.0.24/BK_Horus/...
```

## Ejecutar solo la verificación (CLI)

```bash
.venv/Scripts/python -c "from backup_monitor.runner import run_daily_check; print(run_daily_check())"
```

## Datos locales

| Archivo | Uso |
|---------|-----|
| `data/settings.json` | Config editable también desde la UI |
| `data/backup_monitor.db` | Historial y checklist local (anti-duplicados) |

## Autostart en Windows (recomendado)

Task Scheduler → al inicio de sesión → acción:

`C:\Apps\backup-monitor\run.bat`

## Pruebas

```bash
.venv/bin/python -m unittest discover -s tests -v
```
