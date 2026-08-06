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

> **Importante:** la página http://127.0.0.1:8787 solo funciona **después** de iniciar la app en **ese mismo computador**. Si ve `ERR_CONNECTION_REFUSED`, el servidor no está corriendo.

### Setup automático (Linux / entorno cloud)

```bash
bash scripts/setup-backup-monitor.sh
```

Instala Python deps, crea datos demo, corre tests e inicia el servidor en el puerto **8787**.

### Windows (recomendado — un solo clic)

1. Copie la carpeta `apps/backup-monitor` al PC (ej. `C:\Apps\backup-monitor`).
2. Instale [Python 3.10+](https://www.python.org/downloads/) marcando **Add python.exe to PATH**.
3. Doble clic en **`INICIAR.bat`** (instala/arranca el servidor).
4. Opcional: doble clic en **`abrir.html`** o **`ABRIR-HTML.bat`** para entrar desde una página HTML.
5. Espere a que se abra el navegador. **No cierre** la ventana negra mientras use la app.

La página `abrir.html` comprueba si el servidor está activo en http://127.0.0.1:8787 y te redirige al panel.

### Windows (pasos manuales)

1. Doble clic en **`install.bat`**.
2. Doble clic en **`run.bat`**.
3. Abra http://127.0.0.1:8787

### Linux / macOS

```bash
cd apps/backup-monitor
chmod +x install.sh run.sh
./install.sh
./run.sh
```

Abra http://127.0.0.1:8787

### Si la página no carga

| Síntoma | Causa | Solución |
|---------|-------|----------|
| `ERR_CONNECTION_REFUSED` | No ejecutó `INICIAR.bat` / `run.bat` | Inicie la app y deje la consola abierta |
| Python no encontrado | No está en PATH | Reinstale Python con "Add to PATH" |
| Puerto en uso | Otra instancia en 8787 | Cierre la otra ventana o cambie `web.port` en `data/settings.json` |
| Abre 127.0.0.1 en otro PC | Localhost es solo de esa máquina | Ejecute la app en el mismo PC del navegador |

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
