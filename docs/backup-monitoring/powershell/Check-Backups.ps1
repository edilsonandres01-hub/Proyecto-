#Requires -Version 5.1
<#
.SYNOPSIS
  Valida backups diarios en rutas UNC y produce filas A-Q para el Google Sheet de control.

.DESCRIPTION
  Lee config/targets.json, resuelve la carpeta del mes, busca el archivo del dia,
  normaliza las 17 columnas sin vacios y opcionalmente hace upsert en Google Sheets.

.PARAMETER ConfigPath
  Ruta a targets.json

.PARAMETER ServiceAccountJson
  JSON de Service Account de Google (opcional; si se omite solo genera salida/JSON local)

.PARAMETER DryRun
  No escribe en Sheets; imprime las filas normalizadas

.PARAMETER OutputJson
  Ruta opcional para volcar el resultado JSON

.EXAMPLE
  .\Check-Backups.ps1 -ConfigPath ..\config\targets.json -DryRun
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)]
  [string]$ConfigPath,

  [string]$ServiceAccountJson,

  [switch]$DryRun,

  [string]$OutputJson,

  [int]$MaxRetries = 3
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function Get-MonthFolderName {
  param(
    [datetime]$Date,
    [ValidateSet('short_es', 'long_es')]
    [string]$Style
  )
  $monthsShort = @{
    1 = 'Ene'; 2 = 'Feb'; 3 = 'Mar'; 4 = 'Abr'; 5 = 'May'; 6 = 'Jun'
    7 = 'Jul'; 8 = 'Ago'; 9 = 'Sep'; 10 = 'Oct'; 11 = 'Nov'; 12 = 'Dic'
  }
  $monthsLong = @{
    1 = 'Enero'; 2 = 'Febrero'; 3 = 'Marzo'; 4 = 'Abril'; 5 = 'Mayo'; 6 = 'Junio'
    7 = 'Julio'; 8 = 'Agosto'; 9 = 'Septiembre'; 10 = 'Octubre'; 11 = 'Noviembre'; 12 = 'Diciembre'
  }
  $mm = $Date.ToString('MM')
  $yyyy = $Date.ToString('yyyy')
  if ($Style -eq 'short_es') {
    return Join-Path $yyyy ("{0}_{1}" -f $mm, $monthsShort[[int]$Date.Month])
  }
  return Join-Path $yyyy ("{0}_{1}" -f $mm, $monthsLong[[int]$Date.Month])
}

function Format-SizeHuman {
  param([long]$Bytes)
  if ($Bytes -lt 0) { return '0 GB' }
  if ($Bytes -ge 1GB) { return ('{0:N2} GB' -f ($Bytes / 1GB)) }
  if ($Bytes -ge 1MB) { return ('{0:N2} MB' -f ($Bytes / 1MB)) }
  if ($Bytes -ge 1KB) { return ('{0:N2} KB' -f ($Bytes / 1KB)) }
  return ('{0} B' -f $Bytes)
}

function Assert-NoEmptyFields {
  param([hashtable]$Row, [string[]]$Fields)
  foreach ($f in $Fields) {
    if (-not $Row.ContainsKey($f) -or [string]::IsNullOrWhiteSpace([string]$Row[$f])) {
      throw "Campo vacio no permitido: $f"
    }
  }
}

function Find-DayBackupFile {
  param(
    [string]$ResolvedPath,
    [datetime]$Day,
    [string]$FileGlob = '*.bak'
  )

  if (-not (Test-Path -LiteralPath $ResolvedPath)) {
    return @{ AccessOk = $false; File = $null }
  }

  $dayToken = $Day.ToString('yyyyMMdd')
  $items = @(Get-ChildItem -LiteralPath $ResolvedPath -File -Filter $FileGlob -ErrorAction Stop)

  $byName = @(
    $items | Where-Object {
      $_.Name -match [regex]::Escape($dayToken) -or
      $_.Name -match ("Diario{0}" -f $dayToken)
    }
  )

  $candidates = if ($byName.Count -gt 0) {
    $byName
  } else {
    @(
      $items | Where-Object {
        $_.LastWriteTime.Date -eq $Day.Date -or $_.CreationTime.Date -eq $Day.Date
      }
    )
  }

  if ($candidates.Count -eq 0) {
    return @{ AccessOk = $true; File = $null }
  }

  $chosen = $candidates | Sort-Object Length -Descending | Select-Object -First 1
  return @{ AccessOk = $true; File = $chosen }
}

function Invoke-WithRetry {
  param(
    [scriptblock]$Script,
    [int]$Retries = 3
  )
  $delay = 2
  for ($i = 1; $i -le $Retries; $i++) {
    try {
      return & $Script
    } catch {
      if ($i -eq $Retries) { throw }
      Start-Sleep -Seconds $delay
      $delay = $delay * 2 + 1
    }
  }
}

function New-ChecklistRow {
  param(
    $Config,
    $Target,
    [datetime]$Day,
    $Probe
  )

  $policy = $Config.empty_value_policy
  $minSize = if ($Target.min_size_bytes) { [long]$Target.min_size_bytes } else { [long]$Config.min_size_bytes_default }
  $monthRel = Get-MonthFolderName -Date $Day -Style $Target.month_style
  $resolved = Join-Path $Target.base_path $monthRel
  $fechaSheet = '{0}/{1}/{2}' -f $Day.Day, $Day.Month, $Day.Year

  $row = [ordered]@{
    'Fecha'                         = $fechaSheet
    'Base de Datos'                 = [string]$Target.base_datos
    'Servidor'                      = [string]$Target.servidor
    'Backup Full (Sí/No)'           = [string]$Target.backup_full
    'Backup Diferencial (Sí/No)'    = [string]$Target.backup_diferencial
    'Backup Logs (Sí/No)'           = [string]$Target.backup_logs
    'Ruta Almacenamiento'           = $resolved
    'Archivo Generado'              = $policy.missing_file_name
    'Validación Tamaño'             = $policy.missing_size
    'Hora Programación'             = [string]$Target.hora_programacion
    'Prueba Restauración (Sí/No)'   = $policy.restore_flag
    'Servidor Restauración'         = $policy.not_applicable
    'Resultado Restauración'        = $policy.not_applicable
    'DBCC CHECKDB'                  = $policy.not_applicable
    'Observaciones'                 = 'Pendiente'
    'Responsable'                   = [string]$Config.responsable_default
    'Estado'                        = 'FALLO_AUSENTE'
  }

  if (-not $Probe.AccessOk) {
    $row['Archivo Generado'] = $policy.missing_file_name
    $row['Validación Tamaño'] = $policy.access_error_size
    $row['Estado'] = 'FALLO_ACCESO'
    $row['Observaciones'] = 'No fue posible acceder a la ruta de red'
  } elseif ($null -eq $Probe.File) {
    $row['Archivo Generado'] = $policy.missing_file_name
    $row['Validación Tamaño'] = $policy.missing_size
    $row['Estado'] = 'FALLO_AUSENTE'
    $row['Observaciones'] = 'Archivo de backup del dia no encontrado en la ruta'
  } else {
    $file = $Probe.File
    $sizeHuman = Format-SizeHuman -Bytes ([long]$file.Length)
    $horaArchivo = $file.LastWriteTime.ToString('HH:mm:ss')
    $row['Archivo Generado'] = $file.Name
    $row['Validación Tamaño'] = $sizeHuman

    if ([long]$file.Length -lt $minSize) {
      $row['Estado'] = 'FALLO_TAMANO'
      $row['Observaciones'] = "Tamano por debajo del umbral configurado ($minSize bytes). Hora archivo: $horaArchivo"
    } else {
      $row['Estado'] = 'OK'
      $row['Observaciones'] = "Backup validado automaticamente. Hora archivo: $horaArchivo"
    }
  }

  $fields = @(
    'Fecha', 'Base de Datos', 'Servidor', 'Backup Full (Sí/No)', 'Backup Diferencial (Sí/No)',
    'Backup Logs (Sí/No)', 'Ruta Almacenamiento', 'Archivo Generado', 'Validación Tamaño',
    'Hora Programación', 'Prueba Restauración (Sí/No)', 'Servidor Restauración',
    'Resultado Restauración', 'DBCC CHECKDB', 'Observaciones', 'Responsable', 'Estado'
  )
  Assert-NoEmptyFields -Row $row -Fields $fields
  return $row
}

# --- main ---
if (-not (Test-Path -LiteralPath $ConfigPath)) {
  throw "No se encontro config: $ConfigPath"
}

$config = Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
$day = Get-Date
$tzId = $config.timezone
try {
  $tz = [TimeZoneInfo]::FindSystemTimeZoneById('SA Pacific Standard Time')
  if ($tzId -eq 'America/Bogota') {
    $day = [TimeZoneInfo]::ConvertTimeFromUtc((Get-Date).ToUniversalTime(), $tz)
  }
} catch {
  # usar hora local del host
}

$rows = @()
$alerts = @()

foreach ($target in $config.targets) {
  $monthRel = Get-MonthFolderName -Date $day -Style $target.month_style
  $resolved = Join-Path $target.base_path $monthRel
  $glob = if ($target.file_glob) { $target.file_glob } else { '*.bak' }

  $probe = $null
  try {
    $probe = Invoke-WithRetry -Retries $MaxRetries -Script {
      Find-DayBackupFile -ResolvedPath $resolved -Day $day -FileGlob $glob
    }
  } catch {
    $probe = @{ AccessOk = $false; File = $null }
  }

  $row = New-ChecklistRow -Config $config -Target $target -Day $day -Probe $probe
  $obj = [pscustomobject]$row
  $rows += $obj
  if ($obj.Estado -ne 'OK') {
    $alerts += $obj
  }
}

Write-Host ("Evaluadas {0} bases. Fallos: {1}" -f $rows.Count, $alerts.Count)
$rows | Format-Table -AutoSize 'Fecha', 'Base de Datos', 'Archivo Generado', 'Validación Tamaño', 'Estado'

if ($OutputJson) {
  $rows | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $OutputJson -Encoding UTF8
  Write-Host "JSON escrito en $OutputJson"
}

if ($DryRun) {
  Write-Host 'DryRun: no se escribio en Google Sheets.'
  if ($alerts.Count -gt 0) {
    Write-Warning ("Alertas pendientes: {0}" -f (($alerts | ForEach-Object { $_.'Base de Datos' + '=' + $_.Estado }) -join ', '))
  }
  exit 0
}

if (-not $ServiceAccountJson) {
  Write-Host 'Sin -ServiceAccountJson: filas listas pero Sheets no actualizado. Use Write-SheetRows.ps1 o n8n.'
  exit 0
}

$writeScript = Join-Path $PSScriptRoot 'Write-SheetRows.ps1'
& $writeScript -ConfigPath $ConfigPath -ServiceAccountJson $ServiceAccountJson -Rows $rows

if ($alerts.Count -gt 0) {
  Write-Warning 'Hay fallos de backup. Configure notificacion SMTP/Teams en n8n o el orquestador.'
  exit 2
}

exit 0
