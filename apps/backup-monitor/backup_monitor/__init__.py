"""Backup Monitor — seguimiento diario de backups UNC → checklist 17 columnas."""

__version__ = "1.0.0"

SHEET_COLUMNS = [
    "Fecha",
    "Base de Datos",
    "Servidor",
    "Backup Full (Sí/No)",
    "Backup Diferencial (Sí/No)",
    "Backup Logs (Sí/No)",
    "Ruta Almacenamiento",
    "Archivo Generado",
    "Validación Tamaño",
    "Hora Programación",
    "Prueba Restauración (Sí/No)",
    "Servidor Restauración",
    "Resultado Restauración",
    "DBCC CHECKDB",
    "Observaciones",
    "Responsable",
    "Estado",
]
