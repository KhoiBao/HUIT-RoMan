@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion
title HUIT-RoMan - Quản lý Docker

set "ROOT=%~dp0"
cd /d "%ROOT%"

:MENU
cls
echo ================================================================
echo          HUIT-RoMan - HE THONG QUAN LY PHONG HOP THU VIEN
echo                   TRINH QUAN LY DOCKER DEPLOY
echo ================================================================
echo.
echo  [1] Khoi dong TOAN BO he thong (Web + Backend + DB + MinIO)
echo  [2] Chi khoi dong DICH VU PHU TRO (PostgreSQL + MinIO Storage)
echo  [3] Xem trang thai cac container (docker compose ps)
echo  [4] Xem logs truc tiep theo thoi gian thuc (docker compose logs -f)
echo  [5] Tam dung cac container (docker compose stop)
echo  [6] Tat va go bo cac container (docker compose down)
echo  [7] Reset toan bo (Xoa Volume, Rebuild va chay lai tu dau)
echo  [8] Kiem tra / Cai dat Docker Desktop tren Windows
echo  [0] Thoat
echo.
echo ================================================================
set /p "CHOICE=Nhap lua chon cua ban [1-8, 0]: "

if "%CHOICE%"=="1" goto START_ALL
if "%CHOICE%"=="2" goto START_INFRA
if "%CHOICE%"=="3" goto STATUS
if "%CHOICE%"=="4" goto LOGS
if "%CHOICE%"=="5" goto STOP
if "%CHOICE%"=="6" goto DOWN
if "%CHOICE%"=="7" goto RESET_ALL
if "%CHOICE%"=="8" goto CHECK_INSTALL_DOCKER
if "%CHOICE%"=="0" goto EXIT_SCRIPT
goto MENU

:CHECK_DOCKER
echo.
echo [*] Kiem tra Docker CLI...
where docker >nul 2>&1
if errorlevel 1 (
    echo [LOI] Docker chua duoc cai dat tren may tinh nay!
    echo Vui long cai dat Docker Desktop: https://www.docker.com/products/docker-desktop/
    echo Hoac chon muc [8] trong menu de tu dong cai qua winget.
    pause
    goto MENU
)

echo [*] Kiem tra trang thai Docker Daemon...
docker info >nul 2>&1
if errorlevel 1 (
    echo [CANH BAO] Docker da cai dat nhung Docker Desktop CHUA DUOC BAT!
    echo Vui long mo ung dung Docker Desktop tren Windows va doi Docker bao "Engine running".
    echo.
    echo Nhan phim bat ky sau khi Docker Desktop da chay xong...
    pause >nul
    docker info >nul 2>&1
    if errorlevel 1 (
        echo [LOI] Van chua ket noi duoc Docker Daemon. Vui long kiem tra Docker Desktop!
        pause
        goto MENU
    )
)
echo [OK] Docker san sang hoat dong.

rem Kiem tra file .env
if not exist "%ROOT%.env" (
    echo [*] Khong tim thay file .env, tien hanh sao chep tu .env.example...
    if exist "%ROOT%.env.example" (
        copy "%ROOT%.env.example" "%ROOT%.env" >nul
        echo [OK] Da tao file .env tu .env.example.
    ) else (
        echo [CANH BAO] Khong tim thay file .env.example de sao chep!
    )
)
goto :eof

:START_ALL
call :CHECK_DOCKER
echo.
echo ================================================================
echo [*] Dang build va khoi dong TOAN BO he thong HUIT-RoMan...
echo ================================================================
docker compose up -d --build
if errorlevel 1 (
    echo.
    echo [LOI] Khoi dong Docker that bai. Kiem tra lai loi o tren.
    pause
    goto MENU
)

echo.
echo ================================================================
echo  KHOI DONG THANH CONG! THONG TIN TRUY CAP HE THONG:
echo ================================================================
echo  - Web Frontend:     http://localhost:5173
echo  - Backend API:      http://localhost:5056
echo  - Swagger UI:       http://localhost:5056/swagger
echo  - MinIO Dashboard:  http://localhost:9001 (Port API: 9000)
echo  - PostgreSQL DB:    localhost:5433 (Database: LibraryDb)
echo ================================================================
echo.
pause
goto MENU

:START_INFRA
call :CHECK_DOCKER
echo.
echo ================================================================
echo [*] Dang khoi dong PostgreSQL va MinIO Object Storage...
echo (Phu hop de dev truc tiep Backend & Web tren may host)
echo ================================================================
docker compose up -d db minio
if errorlevel 1 (
    echo [LOI] Khong the khoi dong cac container ho tro.
    pause
    goto MENU
)

echo.
echo [OK] Da bat PostgreSQL (port 5433) va MinIO (port 9000 / 9001).
echo Ban co the chay .\run-backend.bat va .\run-web.bat tren may host.
echo.
pause
goto MENU

:STATUS
call :CHECK_DOCKER
echo.
echo ================================================================
echo             TRANG THAI CAC CONTAINER HUIT-ROMAN
echo ================================================================
docker compose ps
echo ================================================================
echo.
pause
goto MENU

:LOGS
call :CHECK_DOCKER
echo.
echo [*] Dang doc logs container thoi gian thuc (Nhan Ctrl+C de thoat)...
echo.
docker compose logs -f
goto MENU

:STOP
call :CHECK_DOCKER
echo.
echo [*] Dang tam dung cac container...
docker compose stop
echo [OK] Da tam dung cac container.
echo.
pause
goto MENU

:DOWN
call :CHECK_DOCKER
echo.
echo [*] Dang tat va go bo cac container...
docker compose down
echo [OK] Da tat va go bo cac container. Du lieu Volume van duoc bao toan.
echo.
pause
goto MENU

:RESET_ALL
call :CHECK_DOCKER
echo.
echo [CANH BAO] Thao tac nay se XOA TOAN BO DU LIEU trong CSDL va MinIO!
set /p "CONFIRM=Ban co chac chan muon xoa sach va rebuild lai tu dau? (Y/N): "
if /i not "%CONFIRM%"=="Y" (
    echo Da huy thao tac.
    pause
    goto MENU
)

echo.
echo [*] Dang xoa bo container va volume...
docker compose down -v
echo [*] Dang rebuild va khoi dong lai toan bo...
docker compose up -d --build
echo.
echo [OK] Da reset toan bo he thong ve trang thai khoi tao ban dau.
echo.
pause
goto MENU

:CHECK_INSTALL_DOCKER
cls
echo ================================================================
echo             KIEM TRA VA CAI DAT DOCKER DESKTOP
echo ================================================================
echo.
where docker >nul 2>&1
if not errorlevel 1 (
    echo [OK] May tinh da cai dat Docker:
    docker --version
    echo.
    docker info >nul 2>&1
    if not errorlevel 1 (
        echo [OK] Docker Engine dang chay tot!
    ) else (
        echo [!] Docker Desktop da cai nhung chua chay. Hay mo Docker Desktop.
    )
    echo.
    pause
    goto MENU
)

echo [!] May tinh CHUA co Docker.
echo Ban co muon tu dong cai dat Docker Desktop bang Windows Package Manager (winget) khong?
echo.
set /p "INSTALL_WINGET=Chay cai dat Docker Desktop qua winget? (Y/N): "
if /i "%INSTALL_WINGET%"=="Y" (
    echo.
    echo [*] Dang tai va cai dat Docker Desktop qua winget...
    winget install -e --id Docker.DockerDesktop --accept-package-agreements --accept-source-agreements
    echo.
    echo Luu y: Sau khi cai dat xong, can khoi dong lai may tinh (Restart)
    echo hoac dang xuat de Docker cap nhat bien moi truong PATH va WSL2.
    pause
    goto MENU
)

echo.
echo Ban co the tai va cai dat thu cong tai:
echo https://www.docker.com/products/docker-desktop/
echo.
pause
goto MENU

:EXIT_SCRIPT
echo Tam biet!
exit /b 0
