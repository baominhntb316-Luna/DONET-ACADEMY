@echo off
setlocal
chcp 65001 > nul
cd /d "%~dp0"
title DONET ACADEMY - Khởi Chạy 2 Host Backend & Frontend (evolve_01)
cls
echo ===============================================================================
echo                DONET ACADEMY — KIẾN TRÚC 2 HOST TÁCH BIỆT (evolve_01)
echo      Host 1: DONET_Academy.Backend (API + DB Auto-Detect) — http://localhost:5129
echo      Host 2: DONET_Academy.Web (Frontend MVC BFF)        — http://localhost:5128
echo ===============================================================================
echo.

echo [1/4] Đang kiểm tra môi trường .NET 10 SDK...
where dotnet >nul 2>nul
if errorlevel 1 (
    echo [LỖI] Máy tính chưa cài đặt .NET 10 SDK!
    echo Vui lòng tải miễn phí tại: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

REM Dùng cú pháp set "VAR=VALUE" để cmd.exe KHÔNG thêm dấu cách thừa vào cuối giá trị biến
set "ASPNETCORE_ENVIRONMENT=Development"
set "Backend__BaseUrl=http://localhost:5129/"
if "%Tv1__AdminEmail%"=="" set "Tv1__AdminEmail=admin@donet.academy"
if "%Tv1__AdminPassword%"=="" set "Tv1__AdminPassword=Admin@2026!"
if "%Tv1__DemoPassword%"=="" set "Tv1__DemoPassword=Demo@2026!"

echo [2/4] Đang dọn tiến trình demo cũ (nếu có) và biên dịch DONET_Academy.slnx...
taskkill /F /IM DONET_Academy.Backend.exe >nul 2>nul
taskkill /F /IM DONET_Academy.Web.exe >nul 2>nul
dotnet build DONET_Academy.slnx
if errorlevel 1 (
    echo.
    echo [LỖI] Build dự án thất bại. Vui lòng kiểm tra thông báo lỗi ở trên.
    pause
    exit /b 1
)

echo.
echo [3/4] Đang khởi động Backend API (5129) và chờ sẵn sàng...
start "DONET Backend API (5129)" cmd /k dotnet run --project DONET_Academy.Backend --no-build --no-launch-profile --urls http://localhost:5129

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 40;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5129/api/public/home' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 (
    echo [CẢNH BÁO] Backend API (5129) chưa phản hồi sau 20 giây. Hãy kiểm tra cửa sổ "DONET Backend API (5129)".
) else (
    echo     - Backend API (5129) đã sẵn sàng!
)

echo [4/4] Đang khởi động Frontend MVC (5128) và chờ sẵn sàng...
start "DONET Frontend MVC (5128)" cmd /k dotnet run --project DONET_Academy.Web --no-build --no-launch-profile --urls http://localhost:5128

powershell -NoProfile -Command "$ok=$false; for($i=0;$i -lt 30;$i++){ try{ $r=Invoke-WebRequest -Uri 'http://localhost:5128/' -UseBasicParsing -TimeoutSec 2; if($r.StatusCode -lt 500){ $ok=$true; break } } catch{}; Start-Sleep -Milliseconds 500 }; if(-not $ok){ exit 1 }"
if errorlevel 1 (
    echo [CẢNH BÁO] Frontend MVC (5128) chưa phản hồi kịp, vui lòng F5 trình duyệt sau vài giây.
) else (
    echo     - Frontend MVC (5128) đã sẵn sàng! Đang mở trình duyệt...
    start "" "http://localhost:5128"
)

echo.
echo -------------------------------------------------------------------------------
echo    Cổng Người dùng (Web):    http://localhost:5128
echo    Cổng Quản trị (Admin):    http://localhost:5128/Admin
echo    Backend API Host:         http://localhost:5129
echo.
echo    Tài khoản Demo (chỉ hiệu lực ở Development):
echo      - Học sinh:   an.student@donet.academy    / %Tv1__DemoPassword%
echo      - Giáo viên:  binh.teacher@donet.academy  / %Tv1__DemoPassword%
echo      - Quản trị:   %Tv1__AdminEmail%           / %Tv1__AdminPassword%
echo -------------------------------------------------------------------------------
echo.
pause
