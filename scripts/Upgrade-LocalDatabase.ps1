# Windows PowerShell 5.1; local SQL Server, Windows Authentication only.
$ErrorActionPreference='Stop'
$root = Split-Path -Parent $PSScriptRoot
$cfg = Get-Content (Join-Path $root 'backend/EduHub.Web/appsettings.json') -Raw | ConvertFrom-Json
$cs = [System.Data.SqlClient.SqlConnectionStringBuilder]::new([string]$cfg.ConnectionStrings.SqlServer)
if ($cs.DataSource -notin @('localhost','.','(local)') -or $cs.InitialCatalog -ne 'EduHub' -or !$cs.IntegratedSecurity) { throw 'This helper is for the known local EduHub database only. Use SSMS for any other configuration.' }
$connection = [System.Data.SqlClient.SqlConnection]::new($cs.ConnectionString)
function Execute-Sql([string]$sql) {
    $command = $connection.CreateCommand(); $command.CommandText=$sql; $command.CommandTimeout=300
    try { [void]$command.ExecuteNonQuery() } finally { $command.Dispose() }
}
try {
    $connection.Open()
    $cmd=$connection.CreateCommand(); $cmd.CommandText="SELECT CONVERT(nvarchar(4000),SERVERPROPERTY('InstanceDefaultBackupPath'))"
    try { $folder = [string]$cmd.ExecuteScalar() } finally { $cmd.Dispose() }
    if (!$folder) { throw 'SQL backup folder not found. Create a full backup in SSMS and run database/Upgrade-Features.sql manually.' }
    $file = [IO.Path]::Combine($folder, ('EduHub-before-final-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N') + '.bak'))
    $safe=$file.Replace("'","''")
    Execute-Sql "BACKUP DATABASE [EduHub] TO DISK=N'$safe' WITH COPY_ONLY, CHECKSUM;"
    Execute-Sql "RESTORE VERIFYONLY FROM DISK=N'$safe' WITH CHECKSUM;"
    Write-Host "Verified backup: $file"
    Execute-Sql (Get-Content (Join-Path $root 'database/Upgrade-Features.sql') -Raw)
    Write-Host 'Database upgrade complete. Existing records preserved by the additive SQL script.'
} finally { $connection.Dispose() }
