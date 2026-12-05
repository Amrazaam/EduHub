@echo off
cd /d "%~dp0"
dotnet run --project backend\EduHub.Web -- --write-sql
if errorlevel 1 (echo Export failed. & pause & exit /b 1)
echo EF Core SQL Server schema exported. See path printed above.
pause
