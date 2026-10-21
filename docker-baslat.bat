@echo off
chcp 65001 >nul
REM =========================================================
REM  Sunum bilgisayarında çalıştırın (Docker Desktop açık olmalı).
REM  - staj-imajlari.tar varsa imajları internetsiz yükler
REM  - Veritabanını ve web uygulamasını başlatır
REM  - Tarayıcıda sistemi açar
REM =========================================================
cd /d "%~dp0"

docker info >nul 2>&1 || (
    echo HATA: Docker calismiyor. Once Docker Desktop'i acin ve tekrar deneyin.
    pause
    exit /b 1
)

REM İmaj bilgisayarda yoksa ve kayıtlı dosya varsa ondan yükle
docker image inspect staj-otomasyonu-web:latest >nul 2>&1
if errorlevel 1 if exist staj-imajlari.tar (
    echo Imajlar staj-imajlari.tar dosyasindan yukleniyor...
    docker load -i staj-imajlari.tar
)

echo Sistem baslatiliyor...
docker compose up -d || (
    echo HATA: Konteynerler baslatilamadi. "docker compose logs" ile ayrintiya bakin.
    pause
    exit /b 1
)

echo Web uygulamasinin hazir olmasi bekleniyor...
for /l %%i in (1,1,60) do (
    powershell -NoProfile -Command "try { Invoke-WebRequest http://localhost:5026 -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }" && goto hazir
    timeout /t 2 >nul
)
echo Uygulama 2 dakikada acilmadi. "docker compose logs web" ile kontrol edin.
pause
exit /b 1

:hazir
echo Sistem hazir: http://localhost:5026
start http://localhost:5026
exit /b 0
