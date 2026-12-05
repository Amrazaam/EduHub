param([Parameter(Mandatory=$true)][string]$BackendUrl)
$ErrorActionPreference='Stop'
$uri = [Uri]$BackendUrl
if (-not $uri.IsAbsoluteUri -or $uri.Scheme -ne 'https' -or $uri.AbsolutePath -ne '/' -or $uri.Query -or $uri.Fragment -or $uri.UserInfo -or $uri.IsLoopback) { throw 'Enter the public HTTPS backend origin only, e.g. https://your-app.azurewebsites.net' }
$origin = $uri.GetLeftPart([System.UriPartial]::Authority)
$source = Join-Path $PSScriptRoot 'frontend/vercel.example.json'
$dest = Join-Path $PSScriptRoot 'frontend/vercel.json'
$config = Get-Content $source -Raw | ConvertFrom-Json
$config.rewrites[0].destination = "$origin/api/:path*"
$config | ConvertTo-Json -Depth 8 | Set-Content $dest -Encoding ascii
Write-Host "Created $dest. Test $origin/api/health before deploying."
