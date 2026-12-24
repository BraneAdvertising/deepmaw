@echo off
rem Starts DEEPMAW from this source folder. Needs Node.js 22 or newer (https://nodejs.org). The first start downloads Electron (about 130 MB).
cd /d "%~dp0"
where node >nul 2>nul || (echo Please install Node.js from https://nodejs.org first, then double-click this file again. & pause & exit /b 1)
if not exist node_modules\electron call npm install --no-audit --no-fund
call npx electron . %*
if errorlevel 1 pause
