@echo off
chcp 65001 >nul
REM =========================================================
REM  Sunumdan ÖNCE, internet olan bilgisayarda çalıştırın.
REM  Web uygulaması ve SQL Server imajlarını tek bir dosyaya
REM  (staj-imajlari.tar) kaydeder. Bu dosyayı proje klasörüyle
REM  birlikte USB'ye kopyalayın.
REM =========================================================
cd /d "%~dp0"

echo [1/3] SQL Server imaji indiriliyor...
docker pull mcr.microsoft.com/mssql/server:2022-latest || goto hata

echo [2/3] Web uygulamasi imaji derleniyor...
docker compose build web || goto hata

echo [3/3] Imajlar staj-imajlari.tar dosyasina kaydediliyor (birkac dakika surebilir)...
docker save -o staj-imajlari.tar staj-otomasyonu-web:latest mcr.microsoft.com/mssql/server:2022-latest || goto hata

echo.
echo Tamamlandi. Proje klasorunu staj-imajlari.tar ile birlikte sunum bilgisayarina kopyalayin.
pause
exit /b 0

:hata
echo.
echo HATA: Docker Desktop'in acik oldugundan emin olun.
pause
exit /b 1
