@echo off
chcp 65001 >nul
REM =========================================================
REM  Tum bolumleri Docker olmadan (dotnet run ile) tek seferde baslatir:
REM    Bilgisayar Muhendisligi + Teknoloji Fakultesi girisi : http://localhost:5026
REM    Elektrik-Elektronik Muhendisligi                     : http://localhost:5027
REM    Makine Muhendisligi                                  : http://localhost:5028
REM    Mekatronik Muhendisligi                              : http://localhost:5029
REM  Her bolum ayri bir pencerede calisir; kapatmak icin o pencereyi kapatin.
REM  Gereksinim: .NET 9 SDK ve SQL Server LocalDB (veritabanlari ilk acilista kurulur).
REM =========================================================
cd /d "%~dp0"

REM Portlar baska bir program tarafindan kullaniliyorsa (or. Docker konteynerleri) baslatma
for %%p in (5026 5027 5028 5029) do (
    powershell -NoProfile -Command "if (Get-NetTCPConnection -LocalPort %%p -State Listen -ErrorAction SilentlyContinue) { exit 1 } else { exit 0 }"
    if errorlevel 1 (
        echo HATA: %%p portu kullanimda.
        echo Docker konteynerleri calisiyorsa once durdurun:
        echo     docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml stop
        echo Ya da bu bolumler zaten acik olabilir: http://localhost:5026
        pause
        exit /b 1
    )
)

REM Once dort proje sirayla derlenir (dort ayri derlemenin ayni anda calismasi bilgisayari cok yavaslatir).
REM Degismeyen projeler birkac saniyede gecilir; sonra uygulamalar derleme yapmadan (--no-build) hizlica acilir.
echo [1/2] Projeler derleniyor...
for %%d in (Web Eem Makine Mekatronik) do (
    echo     StajOtomasyonu.%%d
    dotnet build src\StajOtomasyonu.%%d --nologo -v q -clp:ErrorsOnly
    if errorlevel 1 (
        echo HATA: StajOtomasyonu.%%d derlenemedi. Yukaridaki hata mesajina bakin.
        pause
        exit /b 1
    )
)

echo [2/2] Bolumler baslatiliyor (her biri ayri pencerede)...
start "Bilgisayar Muhendisligi - 5026" cmd /k dotnet run --no-build --project src\StajOtomasyonu.Web
start "Elektrik-Elektronik Muhendisligi - 5027" cmd /k dotnet run --no-build --project src\StajOtomasyonu.Eem
start "Makine Muhendisligi - 5028" cmd /k dotnet run --no-build --project src\StajOtomasyonu.Makine
start "Mekatronik Muhendisligi - 5029" cmd /k dotnet run --no-build --project src\StajOtomasyonu.Mekatronik

echo Uygulamalarin hazir olmasi bekleniyor (ilk acilista veritabanlari kurulur)...
for /l %%i in (1,1,120) do (
    powershell -NoProfile -Command "try { Invoke-WebRequest http://localhost:5026 -UseBasicParsing -TimeoutSec 2 | Out-Null; exit 0 } catch { exit 1 }" && goto hazir
    timeout /t 3 >nul
)
echo Bilgisayar Muhendisligi 6 dakikada acilmadi. Acilan pencerelerdeki hata mesajlarina bakin.
pause
exit /b 1

:hazir
echo Sistem hazir: http://localhost:5026
start http://localhost:5026
exit /b 0
