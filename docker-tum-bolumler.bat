@echo off
chcp 65001 >nul
REM =========================================================
REM  Tum bolumleri Docker'da baslatir (Docker Desktop acik olmali):
REM    Teknoloji Fakultesi + Bilgisayar Muhendisligi : http://localhost:5026
REM    Elektrik-Elektronik Muhendisligi              : http://localhost:5027
REM    Makine Muhendisligi                           : http://localhost:5028
REM    Mekatronik Muhendisligi                       : http://localhost:5029
REM  .env dosyasi yoksa rastgele veritabani sifresiyle olusturulur.
REM  Ilk calistirmada imajlar derlenir (10-20 dakika); sonraki acilislar hizlidir.
REM  Durdurmak icin: docker-tum-bolumler-durdur.bat
REM =========================================================
cd /d "%~dp0"
set DOSYALAR=-f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml

docker info >nul 2>&1 || (
    echo HATA: Docker calismiyor. Once Docker Desktop'i acin, tamamen acilmasini bekleyin ve tekrar deneyin.
    pause
    exit /b 1
)

if not exist .env (
    echo .env dosyasi olusturuluyor...
    powershell -NoProfile -Command "$s = 'Staj' + (-join ((48..57) + (65..90) + (97..122) | Get-Random -Count 12 | ForEach-Object { [char]$_ })) + '!9a'; Set-Content -Path .env -Encoding ASCII -Value @('# Docker Compose ayarlari (otomatik olusturuldu)', ('SA_SIFRE=' + $s), 'WEB_PORT=5026', 'VERITABANI_PORT=14330')"
)

echo Bolumler derlenip baslatiliyor (ilk seferde 10-20 dakika surebilir)...
docker compose %DOSYALAR% up -d --build || (
    echo HATA: Konteynerler baslatilamadi.
    echo Portlar baska bir program tarafindan kullaniliyor olabilir, or. bolumleri-baslat.bat ile acilan pencereler.
    echo Ayrintilar icin: docker compose %DOSYALAR% logs
    pause
    exit /b 1
)

echo Uygulamalarin hazir olmasi bekleniyor...
for %%p in (5026 5027 5028 5029) do call :bekle %%p

echo.
echo Sistem hazir: http://localhost:5026  (demo hesaplarin sifresi: Staj123!)
if not defined STAJ_TARAYICI_ACMA start http://localhost:5026
exit /b 0

REM Verilen porttaki uygulama yanit verene kadar en fazla 3 dakika bekler
:bekle
for /l %%i in (1,1,60) do (
    powershell -NoProfile -Command "try { Invoke-WebRequest http://localhost:%1/Hesap/Giris -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }" && (
        echo     http://localhost:%1 hazir
        exit /b 0
    )
    timeout /t 3 >nul
)
echo UYARI: http://localhost:%1 acilmadi. Ayrintilar icin: docker compose %DOSYALAR% logs
exit /b 0
