param([switch]$Stripe,[switch]$Storage,[switch]$Email,[switch]$Video,[switch]$Certificate,[string]$FrontendUrl = 'http://localhost:5173')
$ErrorActionPreference='Stop'
$project = Join-Path $PSScriptRoot 'backend/EduHub.Web/EduHub.Web.csproj'
if (!(Test-Path $project)) { throw 'Run this script from the EduHub project root.' }
function Read-Private($label) {
    $secure = Read-Host $label -AsSecureString
    $ptr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($secure)
    try { [Runtime.InteropServices.Marshal]::PtrToStringBSTR($ptr) }
    finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($ptr); $secure.Dispose() }
}
if (!(Get-Content $project -Raw).Contains('<UserSecretsId>')) {
    dotnet user-secrets init --project $project
    if ($LASTEXITCODE -ne 0) { throw 'Unable to initialize User Secrets.' }
}
$values = @{'Stripe:FrontendUrl'=$FrontendUrl; 'Recovery:FrontendUrl'=$FrontendUrl}
if ($Stripe) {
    $key = Read-Private 'Stripe sandbox secret (sk_test_...)'
    $webhook = Read-Private 'Stripe signing secret (whsec_...)'
    if (!$key.StartsWith('sk_test_') -or !$webhook.StartsWith('whsec_')) { throw 'Use a sandbox key and matching webhook signing secret.' }
    $values['Stripe:SecretKey']=$key; $values['Stripe:WebhookSecret']=$webhook
}
if ($Storage) {
    $values['Media:AzureConnectionString']=Read-Private 'Azure Storage connection string'
    $name=Read-Host 'Private container name [eduhub-videos]'
    $values['Media:AzureContainer']=if ($name) {$name} else {'eduhub-videos'}
}
if ($Email) {
    $values['Recovery:SmtpHost']=Read-Host 'SMTP host'
    $port=Read-Host 'SMTP port [587]'
    $values['Recovery:SmtpPort']=if ($port) {$port} else {'587'}
    $values['Recovery:From']=Read-Host 'Verified sender email'
    $values['Recovery:SmtpUsername']=Read-Host 'SMTP username'
    $values['Recovery:SmtpPassword']=Read-Private 'SMTP password'
    $values['Recovery:DevelopmentPickup']=$false
}
if ($Video) { $values['Media:FfmpegPath']=Read-Host 'Absolute path to ffmpeg executable (or ffmpeg on PATH)' }
if ($Certificate) { $values['Certificate:FontPath']=Read-Host 'Absolute path to installed Unicode TTF font' }
# Piped JSON avoids putting credential values in command arguments or source files.
$values | ConvertTo-Json -Compress | dotnet user-secrets set --project $project
if ($LASTEXITCODE -ne 0) { throw 'User Secrets update failed.' }
Write-Host 'Saved locally. Restart the backend. No secrets were added to the repository.'
