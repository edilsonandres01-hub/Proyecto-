# Automatización diaria de seguimiento de backups

Valida cada día los archivos de backup en rutas UNC de `\\192.168.0.24\BK_Horus`, registra el resultado en el Google Sheet de control (17 columnas) y alerta si falta el archivo, el tamaño es anormal o no hay acceso a la red.

## Aplicación recomendada (despliegue en cualquier PC)

Use la app lista para instalar en [`apps/backup-monitor/`](../../apps/backup-monitor/):

- Windows: `install.bat` → `run.bat` → http://127.0.0.1:8787
- Linux/macOS: `./install.sh` → `./run.sh`

Incluye UI local, scheduler diario, SQLite, sync a Google Sheets y alertas SMTP.

## Por qué n8n self-hosted

| Opción | Veredicto |
|--------|-----------|
| Make / Zapier (cloud) | No alcanzan SMB privado sin gateway on-prem |
| Power Automate Desktop | Viable en Windows; más rígido para multi-ruta |
| **n8n self-hosted** | Recomendado: SMB + Google Sheets + alertas + config externa |
| PowerShell + Task Scheduler | Alternativa sin n8n (incluida en este paquete) |

## Contenido del paquete

| Ruta | Uso |
|------|-----|
| [`config/targets.json`](config/targets.json) | Fuente de verdad: BDs, rutas, umbrales, flags SI/NO |
| [`sheets/mapeo-columnas.md`](sheets/mapeo-columnas.md) | Estructura A–Q del Sheet y política cero vacíos |
| [`n8n/workflow-backup-checklist.json`](n8n/workflow-backup-checklist.json) | Workflow importable |
| [`powershell/Check-Backups.ps1`](powershell/Check-Backups.ps1) | Alternativa / motor de validación UNC |
| [`powershell/Write-SheetRows.ps1`](powershell/Write-SheetRows.ps1) | Upsert a Google Sheets vía API (modo standalone) |

## Spreadsheet

- ID: `1womPWQUwGNNUG8wAKuC8cBZytjKE7xz74hVDQVfOEyE`
- gid: `1952398492`
- Columnas: Fecha, Base de Datos, Servidor, Backup Full, Backup Diferencial, Backup Logs, Ruta Almacenamiento, Archivo Generado, Validación Tamaño, Hora Programación, Prueba Restauración, Servidor Restauración, Resultado Restauración, DBCC CHECKDB, Observaciones, Responsable, Estado

Clave anti-duplicado: **Fecha + Base de Datos**.

## Requisitos previos

1. Host Windows (recomendado) o Linux con CIFS, en la misma LAN/VPN que `192.168.0.24`.
2. Cuenta de dominio/local con **lectura** en las rutas UNC de `BK_Horus`.
3. n8n (o solo PowerShell) ejecutándose **como ese usuario** (SMB hereda la identidad del proceso).
4. Google Cloud Service Account con Sheets API habilitada; spreadsheet compartido como **Editor** con el email de la SA.
5. Canal de alerta: SMTP/Gmail y/o webhook de Teams.

## Despliegue n8n (Windows)

1. Instalar [n8n](https://docs.n8n.io/hosting/) en el host LAN.
2. Copiar esta carpeta a una ruta fija, p.ej. `C:\automation\backup-monitoring\`.
3. En el nodo del workflow, apuntar `CONFIG_PATH` a `C:\automation\backup-monitoring\config\targets.json`.
4. Importar `n8n/workflow-backup-checklist.json` (Menu → Import from File).
5. Crear credenciales:
   - **Google Sheets OAuth2 / Service Account**
   - **SMTP** (o Gmail)
6. Ajustar en `targets.json`:
   - `sheet_name` (nombre real de la pestaña del gid `1952398492`)
   - `servidor` por cada BD (`IP\instancia`)
   - `hora_programacion`, flags Full/Diff/Logs, `min_size_bytes`
7. Activar el workflow (Schedule `0 7 * * *`, timezone `America/Bogota`).

### Nodos del flujo (orden)

1. **Schedule Trigger** — diario 07:00 America/Bogota.
2. **Read targets.json** — carga config.
3. **Expand targets** — un item por Base de Datos + ruta del mes.
4. **Execute PowerShell** — lista/valida archivo UNC del día.
5. **Normalize row A–Q** — garantiza cero vacíos.
6. **Google Sheets Lookup** — por Fecha + Base de Datos.
7. **IF** → Update Row o Append Row (17 columnas).
8. **IF Estado ≠ OK** → Email/Teams.
9. Reintentos 3× (backoff) solo en fallos de red/API.

## Despliegue PowerShell (sin n8n)

```powershell
# Ejecutar como el usuario con acceso UNC
cd C:\automation\backup-monitoring\powershell
.\Check-Backups.ps1 -ConfigPath ..\config\targets.json -DryRun
.\Check-Backups.ps1 -ConfigPath ..\config\targets.json `
  -ServiceAccountJson C:\secrets\sheets-sa.json
```

Programar en **Task Scheduler**:

- Trigger: diario 07:00
- Action: `powershell.exe -NoProfile -ExecutionPolicy Bypass -File "...\Check-Backups.ps1" -ConfigPath "...\targets.json" -ServiceAccountJson "...\sheets-sa.json"`
- Run whether user is logged on or not, con la cuenta que tiene acceso al share.

## Carpetas de mes

| `month_style` | Ejemplo |
|---------------|---------|
| `short_es` | `2026\08_Ago` |
| `long_es` | `2026\08_Agosto` |

Archivo del día: preferir coincidencia por nombre `*yyyyMMdd*` / `*DiarioyyyyMMdd*`; si no, por fecha de modificación del día (timezone local), el de mayor tamaño.

## Política de errores

| Situación | Estado | Alerta | Reintento |
|-----------|--------|--------|-----------|
| Archivo ausente | `FALLO_AUSENTE` | Sí | No (negocio) |
| Tamaño &lt; umbral | `FALLO_TAMANO` | Sí | No |
| Share inaccesible | `FALLO_ACCESO` | Sí (crítica) | 3× red |
| Sheets API falla | — | Sí + log local | 3× API |
| Re-run mismo día | Update fila | Solo si sigue en fallo | — |

## Checklist de prueba en host LAN

- [ ] `Test-Path \\192.168.0.24\BK_Horus` responde True con el usuario del servicio.
- [ ] `Check-Backups.ps1 -DryRun` imprime 6 filas A–Q sin campos vacíos.
- [ ] Service Account puede leer/escribir el spreadsheet.
- [ ] Primera corrida real: Append; segunda corrida el mismo día: Update (sin duplicar).
- [ ] Simular carpeta vacía → `FALLO_AUSENTE` + correo.
- [ ] Desconectar share → tras reintentos `FALLO_ACCESO` + alerta.

## Mantenimiento

- Horario → Cron n8n o Task Scheduler / `schedule` en config.
- Nueva BD → objeto en `targets[]` (mismas 17 columnas).
- Umbral → `min_size_bytes`.
- Ago vs Agosto → `month_style`.
- **No alterar headers del Google Sheet.**

## Limitaciones de este entorno cloud

Desde el agente cloud **no** se puede alcanzar `192.168.0.24` ni autenticar el Sheet privado. La validación real debe hacerse en el host LAN con el checklist anterior.
