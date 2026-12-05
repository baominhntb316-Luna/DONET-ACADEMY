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

echo [1/5] Dang kiem tra va khoi dong SQL Server LocalDB (MSSQLLocalDB)...
where sqllocaldb >nul 2>nul
if errorlevel 1 goto :localdb_missing

sqllocaldb info MSSQLLocalDB >nul 2>nul
if errorlevel 1 goto :localdb_create
goto :localdb_start

:localdb_create
echo     - Chua thay instance MSSQLLocalDB, dang khoi tao...
sqllocaldb create MSSQLLocalDB >nul 2>nul

:localdb_start
sqllocaldb start MSSQLLocalDB >nul 2>nul
sqllocaldb info MSSQLLocalDB >nul 2>nul
if errorlevel 1 goto :localdb_warn
echo     - SQL Server LocalDB (localdb)\MSSQLLocalDB da san sang cho DONET_Academy_V2_DB!
goto :check_dotnet

:localdb_missing
echo [CANH BAO] Khong tim thay cong cu sqllocaldb. Backend se thu ket noi DB theo cau hinh mac dinh.
goto :check_dotnet

:localdb_warn
echo [CANH BAO] Chua khoi dong duoc MSSQLLocalDB tu dong. Backend se thu ket noi DB du phong.

:check_dotnet
echo.
echo [2/5] Dang kiem tra moi truong .NET 10 SDK...
where dotnet >nul 2>nul
if errorlevel 1 goto :dotnet_missing
goto :setup_env

:dotnet_missing
echo [LOI] May tinh chua cai dat .NET 10 SDK!
echo Vui long tai mien phi tai: https://dotnet.microsoft.com/download
if not "%DONET_NO_BROWSER%"=="1" pause
exit /b 1

:setup_env
rem Dung cu phap set "VAR=VALUE" de cmd.exe KHONG them dau cach thua vao cuoi bien
set "ASPNETCORE_ENVIRONMENT=Development"
set "Backend__BaseUrl=http://localhost:5129/"
if "%Tv1__AdminEmail%"=="" set "Tv1__AdminEmail=admin@donet.academy"
if "%Tv1__AdminPassword%"=="" set "Tv1__AdminPassword=Admin@2026!"
if "%Tv1__DemoPassword%"=="" set "Tv1__DemoPassword=Demo@2026!"

echo [3/5] Dang don tien trinh demo cu (neu co) va bien dich DONET_Academy.slnx...
taskkill /F /IM DONET_Academy.Backend.exe >nul 2>nul
taskkill /F /IM DONET_Academy.Web.exe >nul 2>nul
dotnet build DONET_Academy.slnx
if errorlevel 1 goto :build_failed
goto :start_backend

:build_failed
echo.
echo [LOI] Build du an that bai. Vui long kiem tra thong bao loi o tren.
if not "%DONET_NO_BROWSER%"=="1" pause
exit /b 1

:start_backend
echo.
echo [4/5] Dang khoi dong Backend API port 5129 va cho san sang...
start "DONET Backend API - 5129" cmd /k dotnet run --project DONET_Academy.Backend --no-build --no-launch-profile --urls http://localhost:5129

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 40;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5129/api/public/home' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 goto :backend_warn
echo     - Backend API port 5129 da san sang!
goto :start_frontend

:backend_warn
echo [CANH BAO] Backend API port 5129 chua phan hoi sau 20 giay. Hay kiem tra cua so DONET Backend API.

:start_frontend
echo [5/5] Dang khoi dong Frontend MVC port 5128 va cho san sang...
start "DONET Frontend MVC - 5128" cmd /k dotnet run --project DONET_Academy.Web --no-build --no-launch-profile --urls http://localhost:5128

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 30;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5128/' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 goto :frontend_warn
echo     - Frontend MVC port 5128 da san sang!
if not "%DONET_NO_BROWSER%"=="1" start "" "http://localhost:5128"
goto :show_summary

:frontend_warn
echo [CANH BAO] Frontend MVC port 5128 chua phan hoi kip, vui long F5 trinh duyet sau vai giay.

:show_summary
echo.
echo -------------------------------------------------------------------------------
echo    Cong Nguoi dung (Web):    http://localhost:5128
echo    Cong Quan tri (Admin):    http://localhost:5128/Admin
echo    Backend API Host:         http://localhost:5129
echo.
echo    Kiem tra CSDL trong Visual Studio Community:
echo      View -^> SQL Server Object Explorer -^> (localdb)\MSSQLLocalDB -^> DONET_Academy_V2_DB
echo.
echo    Tai khoan Demo (chi hieu luc o Development):
echo      - Hoc sinh:   an.student@donet.academy    / %Tv1__DemoPassword%
echo      - Giao vien:  binh.teacher@donet.academy  / %Tv1__DemoPassword%
echo      - Quan tri:   %Tv1__AdminEmail%           / %Tv1__AdminPassword%
echo -------------------------------------------------------------------------------
echo.
if not "%DONET_NO_BROWSER%"=="1" pause
