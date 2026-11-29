# Makine Mühendisliği Staj Otomasyonu

Bu klasör, staj sisteminin Makine Mühendisliği için **ayrı bir kopyasıdır** (Elektrik-Elektronik kopyasından,
o da Bilgisayar Mühendisliği projesinden türetildi). İş akışı aynıdır (başvuru → komisyon → KPTO/SGK →
dijital staj defteri → Form-4 → değerlendirme); kendi veritabanı, ayarları, belgeleri ve demo verisiyle ayrı çalışır.
Diğer bölümlerdeki bir değişiklik buraya kendiliğinden gelmez.

## Çalıştırma

```
cd C:\Users\mrvbi\OneDrive\Desktop\projelerim\stajotomasyonu\stajotomasyonu
dotnet run --project src/StajOtomasyonu.Makine
```

Adres: **http://localhost:5028** · Veritabanı: LocalDB `StajOtomasyonuMakineDb` (ilk açılışta kendiliğinden kurulur).
Teknoloji Fakültesi giriş sayfası Bilgisayar Mühendisliği uygulamasındadır (http://localhost:5026).

Docker ile diğer bölümlerle birlikte:

```
docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml up -d --build
```

## Demo hesaplar (şifre: `Staj123!`)

| Rol | Ad | E-posta |
|---|---|---|
| Komisyon Başkanı | Doç. Dr. Mustafa KUNTOĞLU | komisyon.baskani@makine.example |
| Komisyon Üyesi | Dr. Öğr. Üyesi Havva DEMİRPOLAT | komisyon.uye1@makine.example |
| Komisyon Üyesi | Arş. Gör. Ayşe Sena YAMANER | komisyon.uye2@makine.example |
| Bölüm Başkanı | (birim hesabı) | makine.bolumbaskani@selcuk.edu.tr |
| KPTO | (birim hesabı) | kpto@selcuk.edu.tr |
| İşyeri Sorumlusu | Hakan Güler · Selçuklu Döküm | muhendis@selcukludokum.example |
| İşyeri Sorumlusu | Derya Aksu · Anadolu Otomotiv | muhendis@anadoluotomotiv.example |
| İşyeri Sorumlusu | Serkan Uçar (teknik öğretmen) · Karatay Kalıp | muhendis@karataykalip.example |
| İşyeri Sorumlusu | Okan Yıldırım · Ege Enerji | muhendis@egeenerji.example |
| Öğrenci | Burak Demir (Üretim Stajı başarılı) | 233303047@ogr.selcuk.edu.tr |
| Öğrenci | Ayşe Koç (Üretim Stajı sürüyor, izin talebi var) | 233303015@ogr.selcuk.edu.tr |
| Öğrenci | Can Öztürk (2027 yaz başvurusu incelemede) | 233303033@ogr.selcuk.edu.tr |

Komisyon üyelerinin adları bölüm web sayfasındaki gerçek staj komisyonudur; e-posta adresleri gerçek değildir.
Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. İşyeri sorumlusu onay kodu: `1234` (appsettings `SorumluKodu`).

## Bölüme özel kurallar (Makine Mühendisliği Bölüm Staj Yönergesi)

- **Staj türleri:** Staj 1 = Üretim Stajı (2. sınıftan itibaren), Staj 2 = Organizasyon Stajı (3. sınıftan itibaren); 20'şer iş günü.
- **Staj yeri:** Üretim stajında talaşlı üretim, kaynak, döküm, ısıl işlem, şekillendirme ve montajdan en az üçü ve en az 5 çalışan;
  organizasyon stajında 20'den fazla personel ve en az 5 fonksiyon. Staj mühendis veya teknik öğretmen gözetiminde yapılır.
- **Form-4 (Staj Değerlendirme Formu):** 8 kriter (alan bilgisi, motivasyon, bilgiyi uygulama, inisiyatif, iş kalitesi,
  kurum ortamına uygun davranış, sorumluluk, kişiler arası uyum) ve iki açık uçlu soru (kazanılan beceriler, gelişim önerileri).
- **Mazeretli devamsızlık** toplam 5 iş gününü geçemez (sistem 5 günü aşan izin talebini kabul etmez).
- **Takvim:** başvuru Mart'ın ilk haftası – Nisan'ın son iş günü, sonuçlar Mayıs'ın ilk haftası, Form-5 Mayıs'ın 2. haftası,
  rapor Eylül'ün son haftası.
- **Form-5 (Beyan ve Taahhütname)** sistemdeki sigorta beyanının karşılığıdır. **Form-6** KPTO'dan alınır.
- Firma faaliyet alanları ve sorumlunun mezuniyet bölümleri makine mühendisliğine göredir; öğrenci numarası öneki `233303`.
- Belgeler bölüm web sayfasındaki staj belgeleridir (`Belgeler/`); Form 2 Excel (.xls) dosyasıdır.
- Ayrı çerez adları (`StajOtomasyonu.Makine.*`): diğer bölümlerle aynı tarayıcıda oturumlar karışmaz.

Kaynak: https://selcuk.edu.tr/birim/sayfa/6469/staj-9736
