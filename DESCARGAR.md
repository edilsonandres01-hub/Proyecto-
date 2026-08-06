# Cómo descargar Backup Monitor en otra máquina

Repositorio: **https://github.com/edilsonandres01-hub/Proyecto-**

> Nota: la URL correcta es `Proyecto-` (con guion). No existe el repo `Proyectos`.

## Opción C — Dejarlo en Documents (ruta pedida)

En Windows, después de descargar/descomprimir el ZIP:

1. Entra a `apps\backup-monitor`
2. Doble clic en **`COPIAR-A-DOCUMENTS.bat`**
3. Se copiará todo a:

`C:\Users\edilson.alvarez\Documents\Grabaciones de sonido\backup-monitor`

4. Desde esa carpeta ejecuta **`INICIAR.bat`**

## Opción A — Descargar ZIP (más simple)

1. Abre: https://github.com/edilsonandres01-hub/Proyecto-
2. Botón verde **Code** → **Download ZIP**
3. Descomprime el ZIP
4. Entra a la carpeta: `Proyecto--main/apps/backup-monitor`
5. En Windows: doble clic en **`INICIAR.bat`**
6. Abre el panel: **http://127.0.0.1:8787**  
   (o doble clic en **`abrir.html`**)

## Opción B — Clonar con Git

```bash
git clone https://github.com/edilsonandres01-hub/Proyecto-.git
cd Proyecto-/apps/backup-monitor
```

Windows: doble clic en `INICIAR.bat`  
Linux/macOS:

```bash
chmod +x install.sh run.sh
./install.sh
./run.sh
```

## Qué incluye la descarga

| Ruta | Contenido |
|------|-----------|
| `apps/backup-monitor/` | App completa (UI, scheduler, INICIAR.bat, abrir.html) |
| `docs/backup-monitoring/` | Guía n8n + PowerShell |
| `scripts/setup-backup-monitor.sh` | Instalación automática Linux |

## Requisitos en la otra máquina

- Python 3.10+ (en el instalador de Windows marca **Add python.exe to PATH**)
- Para producción: acceso de red a `\\192.168.0.24`
