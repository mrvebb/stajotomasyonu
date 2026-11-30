#!/usr/bin/env bash
# =========================================================
# Staj Otomasyonu - Ubuntu sanal makine kurulumu (Ubuntu 24.04)
#
# Proje klasörünün içinden çalıştırılır:
#     bash sanal-makine/kurulum.sh
#
# Yaptıkları:
#   1) Docker ve Docker Compose'u kurar, makine açılışında Docker'ı başlatır
#   2) .env dosyası yoksa rastgele güçlü bir veritabanı şifresiyle oluşturur
#   3) Dört bölümü (Bilgisayar, Elektrik-Elektronik, Makine, Mekatronik) Docker'da derleyip başlatır
#      (konteynerler "restart: unless-stopped" olduğu için makine her açıldığında kendiliğinden başlar)
#   4) Masaüstüne "Staj Otomasyonu" kısayolu koyar
# =========================================================
set -euo pipefail

PROJE="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$PROJE"
[ -f docker-compose.yml ] || { echo "HATA: Proje klasörü bulunamadı ($PROJE)."; exit 1; }

DOSYALAR=(-f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml)

echo "==> [1/4] Docker kuruluyor..."
sudo apt-get update -y
sudo apt-get install -y docker.io docker-compose-v2 curl
sudo systemctl enable --now docker
sudo usermod -aG docker "$USER" || true

echo "==> [2/4] .env dosyası hazırlanıyor..."
if [ ! -f .env ]; then
    # SQL Server şifre kuralı: büyük harf, küçük harf, rakam ve sembol
    SIFRE="Staj$(tr -dc 'A-Za-z0-9' </dev/urandom | head -c 12)!9a"
    cat > .env <<EOF
# Docker Compose ayarları (sanal makine kurulumunda otomatik oluşturuldu)
SA_SIFRE=$SIFRE
WEB_PORT=5026
VERITABANI_PORT=14330
EOF
    echo "    .env oluşturuldu."
else
    echo "    Mevcut .env kullanılıyor."
fi

echo "==> [3/4] Bölümler derlenip başlatılıyor (ilk seferde 10-20 dakika sürebilir)..."
sudo docker compose "${DOSYALAR[@]}" up -d --build

echo "    Uygulamaların açılması bekleniyor..."
for port in 5026 5027 5028 5029; do
    for i in $(seq 1 120); do
        curl -fs -o /dev/null "http://localhost:$port/Hesap/Giris" && break
        sleep 3
    done
    if curl -fs -o /dev/null "http://localhost:$port/Hesap/Giris"; then
        echo "    http://localhost:$port hazır"
    else
        echo "    UYARI: http://localhost:$port açılmadı. Kontrol: sudo docker compose ${DOSYALAR[*]} logs"
    fi
done

echo "==> [4/4] Masaüstü kısayolu oluşturuluyor..."
MASAUSTU="$(xdg-user-dir DESKTOP 2>/dev/null || echo "$HOME/Desktop")"
mkdir -p "$MASAUSTU"
KISAYOL="$MASAUSTU/staj-otomasyonu.desktop"
cat > "$KISAYOL" <<EOF
[Desktop Entry]
Type=Application
Name=Staj Otomasyonu
Comment=Selçuk Üniversitesi Teknoloji Fakültesi Staj Otomasyonu
Exec=xdg-open http://localhost:5026
Icon=applications-internet
Terminal=false
EOF
chmod +x "$KISAYOL"
gio set "$KISAYOL" metadata::trusted true 2>/dev/null || true

echo
echo "Kurulum tamamlandı."
echo "  Teknoloji Fakültesi ve Bilgisayar Mühendisliği : http://localhost:5026"
echo "  Elektrik-Elektronik Mühendisliği               : http://localhost:5027"
echo "  Makine Mühendisliği                            : http://localhost:5028"
echo "  Mekatronik Mühendisliği                        : http://localhost:5029"
echo "  Demo hesapların şifresi: Staj123!"
echo
echo "Masaüstündeki 'Staj Otomasyonu' simgesine çift tıklayarak açabilirsiniz."
