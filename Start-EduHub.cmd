@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>&1 || (echo Install the .NET 8 SDK first. & pause & exit /b 1)
where npm >nul 2>&1 || (echo Install Node.js first. & pause & exit /b 1)
echo Restoring .NET packages...
dotnet restore EduHub.sln || goto failed
dotnet build EduHub.sln --no-restore || goto failed
pushd frontend
call npm install --no-audit --no-fund
if errorlevel 1 (popd & goto failed)
popd
start "EduHub Backend" cmd /k dotnet run --project backend\EduHub.Web --no-build --urls http://localhost:5080
start "EduHub React" /D "%~dp0frontend" cmd /k npm run dev
echo Open http://localhost:5173 after both terminals are ready.
start "" http://localhost:5173
exit /b 0
:failed
echo Setup failed. Read the error above and README.md. Do not close this window before copying the error.
pause
exit /b 1
