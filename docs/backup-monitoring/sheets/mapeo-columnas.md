# Mapeo del Google Sheet de seguimiento de backups

## Documento

| Dato | Valor |
|------|-------|
| Spreadsheet ID | `1womPWQUwGNNUG8wAKuC8cBZytjKE7xz74hVDQVfOEyE` |
| gid | `1952398492` |
| URL | https://docs.google.com/spreadsheets/d/1womPWQUwGNNUG8wAKuC8cBZytjKE7xz74hVDQVfOEyE/edit?gid=1952398492#gid=1952398492 |

> Ajustar `sheet_name` en `config/targets.json` al nombre real de la pestaña asociada al gid `1952398492` (no crear pestañas ni columnas nuevas).

## Estructura vigente (17 columnas)

**No usar** la estructura descartada (`Target_ID`, `Nombre_BD`, `Existe`, `Tamano_Bytes`, `Run_ID`, etc.).

| Col | Campo | Obligatorio | Origen / regla |
|-----|-------|-------------|----------------|
| A | Fecha | Sí | Día evaluado (formato fecha del Sheet, p.ej. `1/1/2026`) |
| B | Base de Datos | Sí | `targets[].base_datos` |
| C | Servidor | Sí | `targets[].servidor` (estilo `IP\instancia`) |
| D | Backup Full (Sí/No) | Sí | `targets[].backup_full` → `SI` / `NO` |
| E | Backup Diferencial (Sí/No) | Sí | `targets[].backup_diferencial` → `SI` / `NO` |
| F | Backup Logs (Sí/No) | Sí | `targets[].backup_logs` → `SI` / `NO` |
| G | Ruta Almacenamiento | Sí | UNC resuelta del mes (aunque falle el acceso) |
| H | Archivo Generado | Sí | Nombre real, o `NO_ENCONTRADO` |
| I | Validación Tamaño | Sí | Tamaño legible (`3.23 GB`) o `0 GB` / `FALLO - SIN_ACCESO` |
| J | Hora Programación | Sí | `targets[].hora_programacion` (nunca blank) |
| K | Prueba Restauración (Sí/No) | Sí | Siempre `NO` en este flujo (no restaura) |
| L | Servidor Restauración | Sí | `N/A` |
| M | Resultado Restauración | Sí | `N/A` |
| N | DBCC CHECKDB | Sí | `N/A` |
| O | Observaciones | Sí | Nota OK + hora real del archivo, o motivo de fallo |
| P | Responsable | Sí | `responsable_default` |
| Q | Estado | Sí | `OK` / `FALLO_AUSENTE` / `FALLO_TAMANO` / `FALLO_ACCESO` |

## Política cero vacíos

Antes de Append/Update, el payload debe tener las 17 claves con valor no vacío (`null` y `""` prohibidos).

| Caso | Archivo Generado (H) | Validación Tamaño (I) | Estado (Q) | Observaciones (O) |
|------|----------------------|------------------------|------------|-------------------|
| OK | Nombre real | p.ej. `3.23 GB` | `OK` | `Backup validado automaticamente. Hora archivo: HH:mm:ss` |
| Ausente | `NO_ENCONTRADO` | `0 GB` | `FALLO_AUSENTE` | `Archivo de backup del dia no encontrado en la ruta` |
| Tamaño bajo | Nombre real | tamaño real | `FALLO_TAMANO` | `Tamano por debajo del umbral configurado` |
| Sin acceso | `NO_ENCONTRADO` | `FALLO - SIN_ACCESO` | `FALLO_ACCESO` | `No fue posible acceder a la ruta de red` |

Campos K–N siempre: `NO` / `N/A` / `N/A` / `N/A`.

## Anti-duplicados

Clave lógica: **`Fecha` + `Base de Datos`**.

1. Buscar fila existente con esos dos valores.
2. Si existe → **Update** de columnas A–Q completas.
3. Si no existe → **Append** de una fila con las 17 columnas.

Re-ejecutar el flujo el mismo día no crea filas duplicadas.

## Formato de referencia (registro manual existente)

| Campo | Ejemplo |
|-------|---------|
| Fecha | `1/1/2026` |
| Base de Datos | `EPS_Aseguramiento` |
| Servidor | `192.168.0.54\fps_aseg` |
| Backup Full / Dif / Logs | `SI` / `SI` / `SI` |
| Archivo Generado | `EPS_AseguramientoDiario20260101.bak` |
| Validación Tamaño | `3.23 GB` |
