@echo off
setlocal
cd /d "%~dp0..\frontend"
title EduHub Frontend - 127.0.0.1:5173
where npm >nul 2>&1 || (echo Install Node.js and npm first. & pause & exit /b 1)
if not exist "node_modules\.bin\vite.cmd" (
    echo Installing dependencies...
    call npm ci --no-audit --no-fund
    if errorlevel 1 (echo Installation failed. & pause & exit /b 1)
)
echo Starting Frontend at http://127.0.0.1:5173/ ...
echo Open this URL in your browser once Vite is ready.
call npm run dev
if errorlevel 1 (echo Frontend failed. Read the error above. & pause & exit /b 1)
pause
