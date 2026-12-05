@echo off
setlocal
cd /d "%~dp0"
title DONET ACADEMY - Khoi chay 2 Host Backend va Frontend (evolve_01)
cls
echo ===============================================================================
echo                DONET ACADEMY - KIEN TRUC 2 HOST TACH BIET (evolve_01)
echo      Host 1: DONET_Academy.Backend (API + DB Auto-Detect) - http://localhost:5129
echo      Host 2: DONET_Academy.Web (Frontend MVC BFF)        - http://localhost:5128
echo ===============================================================================
echo.

echo [1/4] Dang kiem tra moi truong .NET 10 SDK...
where dotnet >nul 2>nul
if errorlevel 1 (
    echo [LOI] May tinh chua cai dat .NET 10 SDK!
    echo Vui long tai mien phi tai: https://dotnet.microsoft.com/download
    if not "%DONET_NO_BROWSER%"=="1" pause
    exit /b 1
)

rem Dung cu phap set "VAR=VALUE" de cmd.exe KHONG them dau cach thua vao cuoi bien
set "ASPNETCORE_ENVIRONMENT=Development"
set "Backend__BaseUrl=http://localhost:5129/"
if "%Tv1__AdminEmail%"=="" set "Tv1__AdminEmail=admin@donet.academy"
if "%Tv1__AdminPassword%"=="" set "Tv1__AdminPassword=Admin@2026!"
if "%Tv1__DemoPassword%"=="" set "Tv1__DemoPassword=Demo@2026!"

echo [2/4] Dang don tien trinh demo cu (neu co) va bien dich DONET_Academy.slnx...
taskkill /F /IM DONET_Academy.Backend.exe >nul 2>nul
taskkill /F /IM DONET_Academy.Web.exe >nul 2>nul
dotnet build DONET_Academy.slnx
if errorlevel 1 (
    echo.
    echo [LOI] Build du an that bai. Vui long kiem tra thong bao loi o tren.
    if not "%DONET_NO_BROWSER%"=="1" pause
    exit /b 1
)

echo.
echo [3/4] Dang khoi dong Backend API port 5129 va cho san sang...
start "DONET Backend API - 5129" cmd /k dotnet run --project DONET_Academy.Backend --no-build --no-launch-profile --urls http://localhost:5129

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 40;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5129/api/public/home' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 (
    echo [CANH BAO] Backend API port 5129 chua phan hoi sau 20 giay. Hay kiem tra cua so DONET Backend API.
) else (
    echo     - Backend API port 5129 da san sang!
)

echo [4/4] Dang khoi dong Frontend MVC port 5128 va cho san sang...
start "DONET Frontend MVC - 5128" cmd /k dotnet run --project DONET_Academy.Web --no-build --no-launch-profile --urls http://localhost:5128

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 30;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5128/' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 (
    echo [CANH BAO] Frontend MVC port 5128 chua phan hoi kip, vui long F5 trinh duyet sau vai giay.
) else (
    echo     - Frontend MVC port 5128 da san sang!
    if not "%DONET_NO_BROWSER%"=="1" start "" "http://localhost:5128"
)

echo.
echo -------------------------------------------------------------------------------
echo    Cong Nguoi dung (Web):    http://localhost:5128
echo    Cong Quan tri (Admin):    http://localhost:5128/Admin
echo    Backend API Host:         http://localhost:5129
echo.
echo    Tai khoan Demo (chi hieu luc o Development):
echo      - Hoc sinh:   an.student@donet.academy    / %Tv1__DemoPassword%
echo      - Giao vien:  binh.teacher@donet.academy  / %Tv1__DemoPassword%
echo      - Quan tri:   %Tv1__AdminEmail%           / %Tv1__AdminPassword%
echo -------------------------------------------------------------------------------
echo.
if not "%DONET_NO_BROWSER%"=="1" pause
