[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Server,
    [ValidateRange(1, 65535)][int]$Port = 5432,
    [Parameter(Mandatory)][string]$DatabaseUser,
    [Parameter(Mandatory)]
    [ValidatePattern('^[a-zA-Z_][a-zA-Z0-9_]{0,62}$')]
    [string]$Database,
    [Parameter(Mandatory)][string]$BackupDirectory
)

$ErrorActionPreference = 'Stop'
$dumpTool = (Get-Command pg_dump -CommandType Application -ErrorAction Stop).Source
$restoreTool = (Get-Command pg_restore -CommandType Application -ErrorAction Stop).Source

$directory = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($BackupDirectory)
[IO.Directory]::CreateDirectory($directory) | Out-Null
$stamp = [DateTime]::UtcNow.ToString('yyyyMMddTHHmmssfffZ')
$name = "$Database-$stamp-$([Guid]::NewGuid().ToString('N')).dump"
$archive = Join-Path $directory $name
$partial = "$archive.partial"

try {
    & $dumpTool "--host=$Server" "--port=$Port" "--username=$DatabaseUser" `
        "--dbname=$Database" --format=custom "--file=$partial"
    if ($LASTEXITCODE -ne 0) { throw 'Backup misslyckades.' }

    if (!(Test-Path -LiteralPath $partial) -or (Get-Item -LiteralPath $partial).Length -eq 0) {
        throw 'Ingen backupfil skapades.'
    }

    & $restoreTool --list $partial | Out-Null
    if ($LASTEXITCODE -ne 0) { throw 'Backupfilen kunde inte läsas.' }

    [IO.File]::Move($partial, $archive)
    Write-Output $archive
}
finally {
    if (Test-Path -LiteralPath $partial) {
        Remove-Item -LiteralPath $partial
    }
}
