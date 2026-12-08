[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Server,
    [ValidateRange(1, 65535)][int]$Port = 5432,
    [Parameter(Mandatory)][string]$DatabaseUser,
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-zA-Z_][a-zA-Z0-9_]{0,62}$')]
    [string]$TargetDatabase,
    [Parameter(Mandatory)][string]$BackupFile
)

$ErrorActionPreference = 'Stop'
$createTool = (Get-Command createdb -CommandType Application -ErrorAction Stop).Source
$restoreTool = (Get-Command pg_restore -CommandType Application -ErrorAction Stop).Source
$archive = (Resolve-Path -LiteralPath $BackupFile -ErrorAction Stop).Path

& $restoreTool --list $archive | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Backupfilen kunde inte läsas.' }

& $createTool "--host=$Server" "--port=$Port" "--username=$DatabaseUser" `
    --maintenance-db=postgres --template=template0 $TargetDatabase
if ($LASTEXITCODE -ne 0) {
    throw 'Testdatabasen kunde inte skapas. Ingen återställning har gjorts.'
}

& $restoreTool "--host=$Server" "--port=$Port" "--username=$DatabaseUser" `
    "--dbname=$TargetDatabase" --single-transaction --no-owner --no-privileges $archive
if ($LASTEXITCODE -ne 0) {
    throw 'Återställningen misslyckades och rullades tillbaka. Testdatabasen finns kvar.'
}

Write-Output "Återställt till $TargetDatabase på $Server."
