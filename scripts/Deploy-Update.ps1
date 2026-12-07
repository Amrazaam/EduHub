# EduHub: create a release ZIP from the reviewed main branch, without uploading it.
[CmdletBinding()]
param(
    [string]$ProjectRoot = (Split-Path -Parent $PSScriptRoot),
    [string]$LastDeployedCommit = '',
    [switch]$SchemaReviewed
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
function Invoke-Checked([string]$Exe, [string[]]$Arguments) {
    & $Exe @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Exe failed (exit $LASTEXITCODE). No new release is ready." }
}
function Get-Git([string[]]$Arguments) {
    $result = & git @Arguments
    if ($LASTEXITCODE -ne 0) { throw 'Git command failed.' }
    return $result
}
$root = (Resolve-Path -LiteralPath $ProjectRoot).Path
$private = Join-Path $root '.local'
$privateConfig = Join-Path $private 'web.config'
$temp = $null
$zip = $null
$complete = $false
Push-Location $root
try {
    foreach ($exe in @('git','dotnet','npm.cmd')) { Get-Command $exe -ErrorAction Stop | Out-Null }
    if ((Get-Git @('rev-parse','--show-toplevel')).Replace('/','\').TrimEnd('\') -ne $root.TrimEnd('\')) { throw 'Run only against the EduHub repository root.' }
    if ((Get-Git @('branch','--show-current')) -ne 'main') { throw 'Switch to main after reviewing your changes.' }
    if (Get-Git @('status','--porcelain')) { throw 'Working tree is not clean. Commit/review changes before packaging.' }
    $remote = Get-Git @('remote','get-url','origin')
    if ($remote -notin @('https://github.com/Amrazaam/EduHub.git','git@github.com:Amrazaam/EduHub.git','https://github.com/Amrazaam/EduHub')) { throw 'Unexpected origin. Verify repository ownership.' }
    if (!(Test-Path -LiteralPath $privateConfig -PathType Leaf)) { throw 'Missing .local/web.config. Preserve and verify your private server configuration first.' }
    & git check-ignore -q -- .local/web.config
    if ($LASTEXITCODE -ne 0) { throw '.local/web.config is not ignored by Git.' }
    Invoke-Checked 'git' @('pull','--ff-only','origin','main')
    $head = Get-Git @('rev-parse','HEAD')
    if ($head -ne (Get-Git @('rev-parse','origin/main'))) { throw 'Local main differs from origin/main. Review and push before packaging.' }
    if (Get-Git @('status','--porcelain')) { throw 'Working tree changed after pull.' }
    if (Get-Git @('ls-files','--','.local')) { throw 'Private files are tracked. Stop and fix Git exclusions.' }
    $tracked = @(Get-Git @('ls-files'))
    $unsafe = @($tracked | Where-Object { $_ -match '(^|/)(\.local|\.env[^/]*|secrets\.json|web\.config|appsettings\.(Production|Development|Local)\.json)(/|$)|\.(bak|mdf|ldf|pfx|pem|publishsettings|user)$' -or ($_ -match '/App_Data/media/' -and $_ -ne 'backend/EduHub.Web/App_Data/media/demo.mp4') })
    if ($unsafe.Count) { throw 'Tracked private or user-upload files detected. Inspect git ls-files before proceeding.' }
    # Compare actual known secrets without printing their values. Not an exhaustive secret scanner.
    [xml]$live = Get-Content -LiteralPath $privateConfig -Raw
    $values = New-Object 'System.Collections.Generic.List[string]'
    foreach ($item in $live.SelectNodes('//environmentVariable')) {
        $name = [string]$item.name; $value = [string]$item.value
        if ($name -match 'ConnectionString') {
            try { $cs = New-Object System.Data.Common.DbConnectionStringBuilder; $cs.ConnectionString = $value; foreach ($k in @('Password','Pwd')) { if ($cs.ContainsKey($k)) { $values.Add([string]$cs[$k]) } } } catch { throw 'Could not safely parse private connection string.' }
        } elseif ($name -match 'Password|Secret|ApplicationKey|KeyId|ApiKey|AccessKey') { $values.Add($value) }
    }
    foreach ($value in $values) {
        if ([string]::IsNullOrWhiteSpace($value) -or $value.Length -lt 8) { continue }
        # Pass the pattern through stdin; never place a private value in a command line.
        $hits = $value | & git grep -I -l -F -f - HEAD --
        if ($LASTEXITCODE -eq 0) { throw ('Known private value found in tracked files: ' + ($hits -join ', ')) }
        if ($LASTEXITCODE -ne 1) { throw 'Known-secrets scan could not complete.' }
    }
    $marker = Join-Path $private 'last-deployed.txt'
    if (!$LastDeployedCommit -and (Test-Path -LiteralPath $marker)) { $LastDeployedCommit = (Get-Content -LiteralPath $marker -Raw).Trim() }
    if (!$LastDeployedCommit) { throw 'Supply -LastDeployedCommit with the verified live source commit (first release: confirm a2a8cc1), or set .local/last-deployed.txt after successful deployment.' }
    $base = Get-Git @('rev-parse','--verify',"$LastDeployedCommit^{commit}")
    & git merge-base --is-ancestor $base $head
    if ($LASTEXITCODE -ne 0) { throw 'Live release commit is not an ancestor of main. Review release history.' }
    $schema = @(Get-Git @('diff','--name-only',$base,$head,'--','database/*.sql','backend/EduHub.Data','backend/EduHub.Web/Seed.cs'))
    if ($schema.Count) {
        Write-Host 'Database-related changes detected:'; $schema | ForEach-Object { Write-Host $_ }
        if (!$SchemaReviewed) { throw 'Review the database changes and take a verified server backup. Re-run with -SchemaReviewed only when reviewed. No SQL runs automatically.' }
    }
    $temp = Join-Path ([IO.Path]::GetTempPath()) ('EduHubBuild-' + [guid]::NewGuid().ToString('N'))
    New-Item -ItemType Directory -Path $temp | Out-Null
    $archive = Join-Path $temp 'source.zip'; $src = Join-Path $temp 'source'; $pub = Join-Path $temp 'publish'
    Invoke-Checked 'git' @('archive','--format=zip',"--output=$archive",$head)
    Expand-Archive -LiteralPath $archive -DestinationPath $src
    Push-Location $src
    try {
        Invoke-Checked 'dotnet' @('restore','EduHub.sln')
        Invoke-Checked 'dotnet' @('build','EduHub.sln','-c','Release','--no-restore')
        Invoke-Checked 'dotnet' @('test','tests/EduHub.Tests/EduHub.Tests.csproj','-c','Release')
        Push-Location (Join-Path $src 'frontend')
        try {
            Invoke-Checked 'npm.cmd' @('ci','--no-audit','--no-fund')
            Invoke-Checked 'npm.cmd' @('audit','--audit-level=high')
            Invoke-Checked 'npm.cmd' @('run','build')
        } finally { Pop-Location }
        Invoke-Checked 'dotnet' @('publish','backend/EduHub.Web','-c','Release','-r','win-x86','--self-contained','false','-o',$pub)
    } finally { Pop-Location }
    # Keep IIS deployment shape compatible with the currently deployed private web.config.
    [xml]$generated = Get-Content -LiteralPath (Join-Path $pub 'web.config') -Raw
    $old = $live.SelectSingleNode('//aspNetCore'); $new = $generated.SelectSingleNode('//aspNetCore')
    if (!$old -or !$new) { throw 'Cannot verify IIS hosting configuration.' }
    foreach ($attr in @('processPath','arguments','hostingModel')) {
        if ($old.GetAttribute($attr).Trim() -ne $new.GetAttribute($attr).Trim()) { throw "IIS $attr differs from live private configuration. Reconcile manually before deploying; do not overwrite secrets." }
    }
    $www = Join-Path $pub 'wwwroot'
    New-Item -ItemType Directory -Path $www -Force | Out-Null
    Copy-Item -Path (Join-Path $src 'frontend\dist\*') -Destination $www -Recurse -Force
    foreach ($name in @('web.config','appsettings.Production.json','appsettings.Development.json','appsettings.Local.json','appsettings.Integrations.example.json')) {
        $p = Join-Path $pub $name; if (Test-Path -LiteralPath $p) { Remove-Item -LiteralPath $p -Force }
    }
    Get-ChildItem -LiteralPath $pub -Recurse -File -Filter '*.pdb' | Remove-Item -Force
    $files = @(Get-ChildItem -LiteralPath $pub -Recurse -File -Force)
    foreach ($f in $files) {
        $relative = $f.FullName.Substring($pub.Length).TrimStart([char[]]@('\','/'))
        if ($relative -match '(^|[\\/])(web\.config|\.env[^\\/]*|secrets\.json|\.local|appsettings\.(Production|Development|Local)\.json)([\\/]|$)|\.(bak|mdf|ldf|pfx|pem|zip|db|sqlite)$' -or ($relative -match '^App_Data[\\/]' -and $relative -notmatch '^App_Data[\\/]media[\\/]demo\.mp4$')) { throw "Unexpected private/runtime file in publish: $relative" }
    }
    foreach ($required in @('EduHub.Web.dll','EduHub.Web.deps.json','EduHub.Web.runtimeconfig.json','wwwroot\index.html','appsettings.json')) { if (!(Test-Path -LiteralPath (Join-Path $pub $required) -PathType Leaf)) { throw "Missing publish file: $required" } }
    $settings = Get-Content -LiteralPath (Join-Path $pub 'appsettings.json') -Raw | ConvertFrom-Json
    if ($settings.Demo.Seed -ne $false) { throw 'Production package must keep demo seeding disabled.' }
    $rawSettings = Get-Content -LiteralPath (Join-Path $pub 'appsettings.json') -Raw
    if ($rawSettings -match '(?i)"(?:SecretKey|WebhookSecret|ApplicationKey|SmtpPassword|Password|KeyId|ApiKey|AccessKey)"\s*:\s*"[^"\s][^"]*"|(?:Password|Pwd)\s*=') { throw 'Non-empty sensitive settings detected in appsettings.json.' }
    $releaseDir = Join-Path $private 'deploy'
    New-Item -ItemType Directory -Path $releaseDir -Force | Out-Null
    $short = $head.Substring(0,12)
    $zip = Join-Path $releaseDir ('EduHub-' + $short + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '.zip')
    if (Test-Path -LiteralPath $zip) { throw 'Release archive already exists.' }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [IO.Compression.ZipFile]::CreateFromDirectory($pub,$zip,[IO.Compression.CompressionLevel]::Optimal,$false)
    $check = [IO.Compression.ZipFile]::OpenRead($zip)
    try {
        $entries = @($check.Entries | ForEach-Object { $_.FullName.Replace('\','/') })
        if ('wwwroot/index.html' -notin $entries -or 'EduHub.Web.dll' -notin $entries -or 'web.config' -in $entries) { throw 'ZIP validation failed.' }
    } finally { $check.Dispose() }
    $size = ($files | Measure-Object Length -Sum).Sum
    if ($size -gt 140MB) { throw 'Unpacked release exceeds safe planning limit for 150 MB hosting; check available space.' }
    $complete = $true
    Write-Host "RELEASE READY: $zip" -ForegroundColor Green
    Write-Host "Commit: $head; unpacked: $([math]::Round($size/1MB,2)) MiB; SHA256: $((Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash)"
    Write-Host 'No upload, SQL modification, or live configuration change performed.'
    Write-Host 'Back up live files and DB; upload using HTTPS Somee File Manager. Record deployed commit only after smoke checks pass.'
    explorer.exe "/select,$zip"
} finally {
    Pop-Location
    if (!$complete -and $zip -and (Test-Path -LiteralPath $zip)) { Remove-Item -LiteralPath $zip -Force }
    if ($temp -and (Test-Path -LiteralPath $temp)) { Remove-Item -LiteralPath $temp -Recurse -Force }
}
