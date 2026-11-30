# Staj Otomasyon Sistemi – Çalıştırma

Selçuk Üniversitesi Teknoloji Fakültesi staj otomasyonu. Dört bölüm (Bilgisayar, Elektrik-Elektronik, Makine,
Mekatronik Mühendisliği) Docker konteynerlerinde çalışır; her bölümün kendi veritabanı vardır.

## Gereksinim

- **Docker Desktop** (Windows/Mac): https://www.docker.com/products/docker-desktop/
- İlk çalıştırmada internet bağlantısı (imajlar indirilir ve derlenir).

Başka bir şey (.NET, SQL Server vb.) kurmak gerekmez.

## Çalıştırma (Windows)

1. Projeyi indirin: https://github.com/mrvebb/stajotomasyonu → **Code → Download ZIP**, ZIP'i bir klasöre çıkarın
   (ya da `git clone https://github.com/mrvebb/stajotomasyonu.git`).
2. Docker Desktop'ı açın ve tamamen açılmasını bekleyin.
3. Proje klasöründeki **`docker-tum-bolumler.bat`** dosyasına çift tıklayın.
   İlk çalıştırmada imajlar derlenir (10-20 dakika); sonraki açılışlar birkaç saniye sürer.
   Hazır olunca tarayıcıda sistem kendiliğinden açılır.

Durdurmak için **`docker-tum-bolumler-durdur.bat`** (veriler silinmez). Docker Desktop açık olduğu sürece sistem
arka planda çalışmaya devam eder.

### Mac / Linux

Proje klasöründe bir `.env` dosyası oluşturun:

```
SA_SIFRE=GucluBirSifre123!
WEB_PORT=5026
VERITABANI_PORT=14330
```

Sonra:

```
docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml up -d --build
```

## Adresler

| Bölüm | Adres |
|---|---|
| Teknoloji Fakültesi girişi ve Bilgisayar Mühendisliği | http://localhost:5026 |
| Elektrik-Elektronik Mühendisliği | http://localhost:5027 |
| Makine Mühendisliği | http://localhost:5028 |
| Mekatronik Mühendisliği | http://localhost:5029 |

Fakülte sayfasının solundaki listeden bölümlere geçilebilir.

## Demo hesaplar

Tüm demo hesapların şifresi **`Staj123!`**. Her bölümün giriş sayfasında o bölümün demo hesapları
(öğrenci, komisyon, KPTO, bölüm başkanı, işyeri sorumlusu) tıklanarak seçilebilir. İşyeri sorumlusu onay kodu **`1234`**.

Örnekler:

| Bölüm | Komisyon başkanı | Öğrenci |
|---|---|---|
| Bilgisayar | onur.inan@selcuk.edu.tr | 233301047@ogr.selcuk.edu.tr |
| Elektrik-Elektronik | komisyon.baskani@eem.example | 233302047@ogr.selcuk.edu.tr |
| Makine | komisyon.baskani@makine.example | 233303047@ogr.selcuk.edu.tr |
| Mekatronik | komisyon.baskani@mekatronik.example | 233304047@ogr.selcuk.edu.tr |

KPTO: `kpto@selcuk.edu.tr` (her bölümde).

## Notlar

- Demo verisi her bölümün veritabanı boşken ilk açılışta yüklenir. Sıfırlamak için:
  `docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml down -v`
- Docker olmadan (.NET 9 SDK ve SQL Server LocalDB ile) çalıştırmak için `bolumleri-baslat.bat`.
- Bölümlere özel ayrıntılar: `src/StajOtomasyonu.Eem/BENIOKU.md`, `src/StajOtomasyonu.Makine/BENIOKU.md`,
  `src/StajOtomasyonu.Mekatronik/BENIOKU.md`.
