@echo off
chcp 65001 >nul
REM Docker'da calisan tum bolumleri durdurur. Veritabani ve yuklenen dosyalar silinmez;
REM tekrar baslatmak icin docker-tum-bolumler.bat dosyasini calistirin.
cd /d "%~dp0"
docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml stop
echo Tum bolumler durduruldu.
pause
