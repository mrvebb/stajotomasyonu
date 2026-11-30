# Mekatronik Mühendisliği Staj Otomasyonu

Bu klasör, staj sisteminin Mekatronik Mühendisliği için **ayrı bir kopyasıdır** (Elektrik-Elektronik kopyasından,
o da Bilgisayar Mühendisliği projesinden türetildi). İş akışı aynıdır (başvuru → komisyon → KPTO/SGK →
dijital staj defteri → Form-4 → değerlendirme); kendi veritabanı, ayarları, belgeleri ve demo verisiyle ayrı çalışır.

## Çalıştırma

Tüm bölümleri birlikte başlatmak için proje klasöründeki `bolumleri-baslat.bat` dosyasını çalıştırın. Yalnızca bu bölüm:

```
cd C:\Users\mrvbi\OneDrive\Desktop\projelerim\stajotomasyonu\stajotomasyonu
dotnet run --project src/StajOtomasyonu.Mekatronik
```

Adres: **http://localhost:5029** · Veritabanı: LocalDB `StajOtomasyonuMekatronikDb` (ilk açılışta kendiliğinden kurulur).

Docker ile tüm bölümler:

```
docker compose -f docker-compose.yml -f docker-compose.eem.yml -f docker-compose.makine.yml -f docker-compose.mekatronik.yml up -d --build
```

## Demo hesaplar (şifre: `Staj123!`)

| Rol | Ad | E-posta |
|---|---|---|
| Komisyon Başkanı | Staj Komisyonu Başkanı | komisyon.baskani@mekatronik.example |
| Komisyon Üyesi | Staj Komisyonu Üyesi | komisyon.uye1@mekatronik.example |
| Bölüm Başkanı | (birim hesabı) | mekatronik.bolumbaskani@selcuk.edu.tr |
| KPTO | (birim hesabı) | kpto@selcuk.edu.tr |
| İşyeri Sorumlusu | Emre Tunç · Konya Robotik | muhendis@konyarobotik.example |
| İşyeri Sorumlusu | Gizem Karaca · Anadolu Savunma | muhendis@anadolusavunma.example |
| İşyeri Sorumlusu | Murat Ekinci · Ege Özel Makine | muhendis@egeozelmakine.example |
| Öğrenci | Deniz Yalçın (Staj 1 başarılı) | 233304047@ogr.selcuk.edu.tr |
| Öğrenci | Kerem Aslan (Staj 1 sürüyor, izin talebi var) | 233314015@ogr.selcuk.edu.tr |
| Öğrenci | Sude Erdem (2027 yaz başvurusu incelemede) | 233304033@ogr.selcuk.edu.tr |

Bölümün staj komisyonu üyeleri web sayfasında yayımlanmadığı için komisyon hesapları görev adıyla açıldı; gerçek adlar
komisyon panelinden (Yönetim > Komisyon Üyeleri) ya da `Data/DemoVeriYukleyici.cs` dosyasından girilebilir.
Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. İşyeri sorumlusu onay kodu: `1234`.

## Bölüme özel ayarlar

- **Öğrenci numaraları `233304` veya `233314` ile başlar.** Sistem Ayarları'nda öğrenci no öneki virgülle ayrılmış
  liste olarak tutulur (`233304,233314`); kayıt ekranı iki öneki de kabul eder.
- Takvim bölümün staj sürecine göre: bilgilendirme toplantısı Mart'ın ilk haftası, Form-2 Mayıs sonuna kadar,
  sonuçlar Mart/Nisan/Mayıs/Haziran'ın ilk haftası, staj defteri güz döneminin 2. haftası sonuna kadar.
- **Form-4** bölümün formuna (TF-MKM-SF-04) göredir: 7 kriter (Elektrik-Elektronik ile aynı kriterler).
- Firma faaliyet alanları: otomasyon ve robotik, gömülü sistemler, makine imalatı, otomotiv, savunma/havacılık,
  tasarım ve Ar-Ge, işletmenin bakım/otomasyon birimi. Sorumlunun mezuniyeti: mekatronik, makine, elektrik-elektronik,
  kontrol ve otomasyon, elektronik ve haberleşme, bilgisayar veya imalat mühendisliği.
- Belgeler bölüm web sayfasındaki staj dokümanlarıdır (`Belgeler/`). Bölüm sayfasındaki Fakülte Staj Uygulama Yönergesi
  eski sürüm olduğu (60 iş günü) için yerine fakültenin güncel 2023 yönergesi (20+20 iş günü) konuldu. Örnek Staj Defteri
  (16 MB) eklenmedi.
- Ayrı çerez adları (`StajOtomasyonu.Mekatronik.*`): diğer bölümlerle aynı tarayıcıda oturumlar karışmaz.

Kaynak: https://selcuk.edu.tr/birim/sayfa/6466/formlar-7978 ve https://selcuk.edu.tr/birim/sayfa/6466/belgeler-7979
