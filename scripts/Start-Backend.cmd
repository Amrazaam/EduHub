@echo off
setlocal
cd /d "%~dp0.."
title EduHub Backend - localhost:5080
where dotnet >nul 2>&1 || (echo Install .NET SDK first. & pause & exit /b 1)
set "ASPNETCORE_ENVIRONMENT=Development"
set "DOTNET_ENVIRONMENT=Development"
echo Starting Backend at http://localhost:5080 ...
echo Make sure local SQL Server is running and configured.
dotnet run --project backend\EduHub.Web --no-launch-profile --urls http://localhost:5080
if errorlevel 1 (echo Backend failed. Read the error above. & pause & exit /b 1)
pause
