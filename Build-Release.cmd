@echo off
setlocal
cd /d "%~dp0"
pushd frontend
call npm install --no-audit --no-fund || (popd & exit /b 1)
call npm run build || (popd & exit /b 1)
popd
if not exist backend\EduHub.Web\wwwroot mkdir backend\EduHub.Web\wwwroot
xcopy /E /I /Y frontend\dist backend\EduHub.Web\wwwroot >nul
if errorlevel 1 exit /b 1
dotnet publish backend\EduHub.Web -c Release -o release || exit /b 1
echo Built release. For LOCAL demo only, run Run-Local-Release.cmd
