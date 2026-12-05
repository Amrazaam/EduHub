@echo off
setlocal
set "Media__StoragePath=%~dp0backend\EduHub.Web\App_Data\media"
cd /d "%~dp0release"
set ASPNETCORE_ENVIRONMENT=Development
dotnet EduHub.Web.dll --urls http://localhost:5080
pause
