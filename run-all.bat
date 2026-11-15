@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion
title HUIT-RoMan - Khởi động toàn bộ hệ thống

set "ROOT=%~dp0"
cd /d "%ROOT%"

cls
echo ================================================================
echo          HUIT-RoMan - HE THONG QUAN LY PHONG HOP THU VIEN
echo               TRINH KHOI DONG TOAN BO HE THONG
echo ================================================================
echo.
echo  [1] Chay truc tiep may host (Khuyen dung - Local Fast Dev)
echo      - Tu dong mo cua so Backend .NET (Port 5056)
echo      - Tu dong mo cua so Web Frontend Vite (Port 5173)
echo      - Tu dong mo trinh duyet vao trang chu Web
echo.
echo  [2] Chay toan bo bang Docker Compose (Container hoa 4 service)
echo      - PostgreSQL + MinIO + Backend API + Web Nginx
echo.
echo  [0] Thoat
echo ================================================================
set "CHOICE=1"
set /p "CHOICE=Nhap lua chon [1, 2, 0] (Mac dinh [1] - Nhan Enter): "

if "%CHOICE%"=="1" goto RUN_LOCAL
if "%CHOICE%"=="2" goto RUN_DOCKER
if "%CHOICE%"=="0" goto EXIT_SCRIPT
goto RUN_LOCAL

:RUN_LOCAL
echo.
echo ================================================================
echo [*] Dang khoi dong Backend API va Web Frontend...
echo ================================================================

rem Giai phong port neu Docker container dang chay ngam
docker compose stop api web db >nul 2>&1

rem 1. Khoi dong Backend trong cua so rieng
echo [1/3] Mo cua so Backend API (.NET 8)...
start "HUIT-RoMan - Backend API" cmd /k "title HUIT-RoMan - Backend API && cd /d "%ROOT%" && call "%ROOT%run-backend.bat""

rem 2. Khoi dong Web trong cua so rieng
echo [2/3] Mo cua so Web Frontend (React + Vite)...
start "HUIT-RoMan - Web Frontend" cmd /k "title HUIT-RoMan - Web Frontend && cd /d "%ROOT%" && call "%ROOT%run-web.bat""

rem 3. Doi 3 giay de server khoi tao roi mo trinh duyet
echo [3/3] Doi may chu khoi tao va tu dong mo trinh duyet...
timeout /t 3 /nobreak >nul
start http://localhost:5173

echo.
echo ================================================================
echo  DA KHOI DONG THANH CONG! THONG TIN TRUY CAP:
echo ================================================================
echo  * Web Portal:       http://localhost:5173
echo  * Backend API:      http://localhost:5056
echo  * Swagger Docs:     http://localhost:5056/swagger
echo  * MinIO S3 (Neu co): http://localhost:9000 (Console: :9001)
echo.
echo  TAI KHOAN DANG NHAP THU NGHIEM (Mat khau: Huit@123):
echo  - Quan tri vien / Thu thu:  400123001
echo  - Sinh vien:                2001230399
echo  - Giang vien:               10010001
echo ================================================================
echo.
echo Meo: De tat he thong, dong 2 cua so cmd Backend va Web da mo.
echo.
pause
goto EXIT_SCRIPT

:RUN_DOCKER
echo.
echo ================================================================
echo [*] Dang kiem tra va khoi dong bang Docker Compose...
echo ================================================================

where docker >nul 2>&1
if errorlevel 1 (
    echo [LOI] May tinh chua cai dat Docker!
    echo Vui long mo run-docker.bat de duoc huong dan cai dat.
    pause
    goto EXIT_SCRIPT
)

docker info >nul 2>&1
if errorlevel 1 (
    echo [CANH BAO] Docker Desktop chua duoc mo. Vui long mo Docker Desktop truoc!
    pause
    goto EXIT_SCRIPT
)

echo [*] Dang chay docker compose up -d --build...
docker compose up -d --build
if errorlevel 1 (
    echo.
    echo [LOI] Khong the khoi dong Docker Compose.
    pause
    goto EXIT_SCRIPT
)

echo [*] Cho he thong san sang trong 4 giay...
timeout /t 4 /nobreak >nul
start http://localhost:5173

echo.
echo ================================================================
echo  DOCKER DA KHOI DONG! TRUY CAP HE THONG:
echo ================================================================
echo  * Web Portal:       http://localhost:5173
echo  * Backend API:      http://localhost:5056
echo  * Swagger Docs:     http://localhost:5056/swagger
echo  * MinIO Console:    http://localhost:9001
echo ================================================================
echo.
pause
goto EXIT_SCRIPT

:EXIT_SCRIPT
exit /b 0
