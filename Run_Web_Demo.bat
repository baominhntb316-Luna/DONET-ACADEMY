@echo off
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

echo [1/3] Đang kiểm tra môi trường .NET 10 SDK...
where dotnet >nul 2>nul
if errorlevel 1 (
    echo [LỖI] Máy tính chưa cài đặt .NET 10 SDK!
    echo Vui lòng tải miễn phí tại: https://dotnet.microsoft.com/download
    pause
    exit /b 1
)

REM Thiết lập biến môi trường demo cục bộ (chỉ dùng cho Development khi user chưa tự cấu hình)
if "%Tv1__AdminEmail%"=="" set "Tv1__AdminEmail=admin@donet.academy"
if "%Tv1__AdminPassword%"=="" set "Tv1__AdminPassword=Admin@2026!"
if "%Tv1__DemoPassword%"=="" set "Tv1__DemoPassword=Demo@2026!"

echo [2/3] Đang khởi động đồng thời Backend API (5129) và Frontend MVC (5128)...
start "DONET Backend API (5129)" cmd /k "set ASPNETCORE_ENVIRONMENT=Development && set Tv1__AdminEmail=%Tv1__AdminEmail% && set Tv1__AdminPassword=%Tv1__AdminPassword% && set Tv1__DemoPassword=%Tv1__DemoPassword% && dotnet run --project DONET_Academy.Backend --no-launch-profile --urls http://localhost:5129"
timeout /t 3 /nobreak > nul
start "DONET Frontend MVC (5128)" cmd /k "set ASPNETCORE_ENVIRONMENT=Development && set Backend__BaseUrl=http://localhost:5129/ && dotnet run --project DONET_Academy.Web --launch-profile http"

echo [3/3] Đang mở trình duyệt web tại http://localhost:5128 ...
timeout /t 3 /nobreak > nul
start "" "http://localhost:5128"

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
