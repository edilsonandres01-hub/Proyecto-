#Requires -Version 5.1
<#
.SYNOPSIS
  Upsert de filas A-Q en Google Sheets (clave Fecha + Base de Datos).

.DESCRIPTION
  Usa Service Account JWT + Sheets API v4. Requiere que el spreadsheet
  este compartido como Editor con el email de la SA.

  Dependencia: no usa modulos externos; firma JWT con .NET si hay certificado,
  o espera un access token pregenerado via -AccessToken.

  Para produccion sencilla se recomienda n8n (credencial Google Sheets).
  Este script soporta:
    1) -AccessToken (obtenido por gcloud / n8n / otro)
    2) -ServiceAccountJson + .NET RSA (Windows PowerShell 5.1+ / PowerShell 7)

.PARAMETER Rows
  Objetos con las 17 columnas del checklist (salida de Check-Backups.ps1)
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)]
  [string]$ConfigPath,

  [Parameter(Mandatory = $true)]
  [object[]]$Rows,

  [string]$ServiceAccountJson,

  [string]$AccessToken,

  [int]$MaxRetries = 3
)

Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

function ConvertTo-Base64Url {
  param([byte[]]$Bytes)
  $b64 = [Convert]::ToBase64String($Bytes)
  return ($b64.TrimEnd('=') -replace '\+', '-' -replace '/', '_')
}

function Get-GoogleAccessTokenFromSa {
  param([string]$JsonPath)

  if (-not (Test-Path -LiteralPath $JsonPath)) {
    throw "Service account JSON no encontrado: $JsonPath"
  }

  $sa = Get-Content -LiteralPath $JsonPath -Raw -Encoding UTF8 | ConvertFrom-Json
  $now = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
  $header = '{"alg":"RS256","typ":"JWT"}'
  $scope = 'https://www.googleapis.com/auth/spreadsheets'
  $claim = @{
    iss = $sa.client_email
    scope = $scope
    aud = 'https://oauth2.googleapis.com/token'
    exp = $now + 3600
    iat = $now
  } | ConvertTo-Json -Compress

  $headerB = ConvertTo-Base64Url -Bytes ([Text.Encoding]::UTF8.GetBytes($header))
  $claimB = ConvertTo-Base64Url -Bytes ([Text.Encoding]::UTF8.GetBytes($claim))
  $unsigned = "$headerB.$claimB"

  $pem = $sa.private_key
  $rsa = [System.Security.Cryptography.RSA]::Create()
  # ImportPkcs8 / PEM: PowerShell 7+ preferred; on Windows 5.1 use CNG if available
  try {
    $rsa.ImportFromPem($pem)
  } catch {
    throw "No se pudo importar la private_key RSA. Use PowerShell 7+ o pase -AccessToken. Detalle: $($_.Exception.Message)"
  }

  $sig = $rsa.SignData(
    [Text.Encoding]::UTF8.GetBytes($unsigned),
    [System.Security.Cryptography.HashAlgorithmName]::SHA256,
    [System.Security.Cryptography.RSASignaturePadding]::Pkcs1
  )
  $jwt = "$unsigned.$(ConvertTo-Base64Url -Bytes $sig)"

  $body = @{
    grant_type = 'urn:ietf:params:oauth:grant-type:jwt-bearer'
    assertion  = $jwt
  }
  $tokenResponse = Invoke-RestMethod -Method Post -Uri 'https://oauth2.googleapis.com/token' -Body $body -ContentType 'application/x-www-form-urlencoded'
  return $tokenResponse.access_token
}

function Invoke-SheetsApi {
  param(
    [string]$Method,
    [string]$Uri,
    [string]$Token,
    [object]$Body = $null
  )
  $headers = @{ Authorization = "Bearer $Token" }
  $params = @{
    Method  = $Method
    Uri     = $Uri
    Headers = $headers
  }
  if ($null -ne $Body) {
    $params.ContentType = 'application/json'
    $params.Body = ($Body | ConvertTo-Json -Depth 8 -Compress)
  }
  return Invoke-RestMethod @params
}

function Get-SheetTitleByGid {
  param([string]$SpreadsheetId, [string]$Gid, [string]$Token)
  $meta = Invoke-SheetsApi -Method Get -Token $Token -Uri ("https://sheets.googleapis.com/v4/spreadsheets/{0}?fields=sheets.properties" -f $SpreadsheetId)
  foreach ($s in $meta.sheets) {
    if ([string]$s.properties.sheetId -eq [string]$Gid) {
      return [string]$s.properties.title
    }
  }
  throw "No se encontro hoja con gid=$Gid. Configure sheet_name manualmente en targets.json."
}

$config = Get-Content -LiteralPath $ConfigPath -Raw -Encoding UTF8 | ConvertFrom-Json
$token = $AccessToken
if (-not $token) {
  if (-not $ServiceAccountJson) { throw 'Indique -AccessToken o -ServiceAccountJson' }
  $token = Get-GoogleAccessTokenFromSa -JsonPath $ServiceAccountJson
}

$spreadsheetId = $config.spreadsheet_id
$sheetName = $config.sheet_name
if ([string]::IsNullOrWhiteSpace($sheetName) -or $sheetName -eq 'Checklist_Backups') {
  try {
    $sheetName = Get-SheetTitleByGid -SpreadsheetId $spreadsheetId -Gid $config.sheet_gid -Token $token
  } catch {
    Write-Warning $_.Exception.Message
  }
}

$rangeAll = "'{0}'!A:Q" -f $sheetName
$existing = Invoke-SheetsApi -Method Get -Token $token -Uri (
  "https://sheets.googleapis.com/v4/spreadsheets/{0}/values/{1}" -f $spreadsheetId, [uri]::EscapeDataString($rangeAll)
)

$values = @()
if ($existing.values) { $values = $existing.values }

# Map Fecha|Base de Datos -> row index (1-based in Sheets)
$index = @{}
for ($i = 1; $i -lt $values.Count; $i++) {
  $r = $values[$i]
  if ($r.Count -lt 2) { continue }
  $key = ('{0}|{1}' -f $r[0], $r[1])
  $index[$key] = $i + 1
}

$headerOrder = @(
  'Fecha', 'Base de Datos', 'Servidor', 'Backup Full (Sí/No)', 'Backup Diferencial (Sí/No)',
  'Backup Logs (Sí/No)', 'Ruta Almacenamiento', 'Archivo Generado', 'Validación Tamaño',
  'Hora Programación', 'Prueba Restauración (Sí/No)', 'Servidor Restauración',
  'Resultado Restauración', 'DBCC CHECKDB', 'Observaciones', 'Responsable', 'Estado'
)

$toAppend = @()
$updates = @()

foreach ($row in $Rows) {
  $ht = @{}
  if ($row -is [hashtable] -or $row -is [System.Collections.Specialized.OrderedDictionary]) {
    foreach ($k in $row.Keys) { $ht[$k] = $row[$k] }
  } else {
    foreach ($p in $row.PSObject.Properties) { $ht[$p.Name] = $p.Value }
  }

  $line = @()
  foreach ($col in $headerOrder) {
    $v = [string]$ht[$col]
    if ([string]::IsNullOrWhiteSpace($v)) {
      throw "Fila con campo vacio '$col' para $($ht['Base de Datos'])"
    }
    $line += $v
  }

  $key = ('{0}|{1}' -f $ht['Fecha'], $ht['Base de Datos'])
  if ($index.ContainsKey($key)) {
    $rowNum = $index[$key]
    $updates += @{
      range = ("'{0}'!A{1}:Q{1}" -f $sheetName, $rowNum)
      values = @(, $line)
    }
  } else {
    $toAppend += , $line
  }
}

$attempt = {
  param($scriptBody)
  $delay = 2
  for ($i = 1; $i -le $MaxRetries; $i++) {
    try { return & $scriptBody } catch {
      if ($i -eq $MaxRetries) { throw }
      Start-Sleep -Seconds $delay
      $delay = $delay * 2 + 1
    }
  }
}

if ($updates.Count -gt 0) {
  & $attempt {
    $body = @{
      valueInputOption = 'USER_ENTERED'
      data = $updates
    }
    Invoke-SheetsApi -Method Post -Token $token -Body $body -Uri (
      "https://sheets.googleapis.com/v4/spreadsheets/{0}/values:batchUpdate" -f $spreadsheetId
    ) | Out-Null
  }
  Write-Host ("Actualizadas {0} filas existentes." -f $updates.Count)
}

if ($toAppend.Count -gt 0) {
  & $attempt {
    $body = @{
      values = $toAppend
    }
    $appendRange = "'{0}'!A:Q" -f $sheetName
    Invoke-SheetsApi -Method Post -Token $token -Body $body -Uri (
      "https://sheets.googleapis.com/v4/spreadsheets/{0}/values/{1}:append?valueInputOption=USER_ENTERED&insertDataOption=INSERT_ROWS" -f $spreadsheetId, [uri]::EscapeDataString($appendRange)
    ) | Out-Null
  }
  Write-Host ("Agregadas {0} filas nuevas." -f $toAppend.Count)
}

Write-Host 'Upsert Google Sheets completado.'
