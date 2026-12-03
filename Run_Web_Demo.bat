@echo off
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
 echo .NET 10 SDK is required.
 pause
 exit /b 1
)
echo Starting Backend (Development) and Frontend MVC.
echo To configure admin/demo accounts, follow docs\TV1_INTEGRATION.md.
start "DONET Backend" cmd /k "dotnet run --project DONET_Academy.Backend --launch-profile Backend"
start "DONET Frontend" cmd /k "dotnet run --project DONET_Academy.Web --launch-profile http"
