$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
function Check-Exit { if ($LASTEXITCODE -ne 0) { throw 'Previous command failed; review the output before proceeding.' } }
dotnet build EduHub.sln; Check-Exit
dotnet test tests/EduHub.Tests/EduHub.Tests.csproj; Check-Exit
Push-Location frontend
try {
    npm.cmd install --save-exact video.js@8.24.1; Check-Exit
    npm.cmd run build; Check-Exit
    npm.cmd audit; Check-Exit
} finally { Pop-Location }
Write-Host 'Build and automated checks complete. Run the database upgrade before starting the servers.'
