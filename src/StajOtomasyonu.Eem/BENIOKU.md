# Elektrik-Elektronik Mühendisliği Staj Otomasyonu

Bu klasör, Bilgisayar Mühendisliği staj sisteminin (`src/StajOtomasyonu.Web`) **ayrı bir kopyasıdır**.
İş akışı aynıdır (başvuru → komisyon → KPTO/SGK → dijital staj defteri → Form-4 → değerlendirme),
ama kendi veritabanı, ayarları, belgeleri ve demo verisiyle ayrı çalışır. Bilgisayar Mühendisliği
projesindeki bir değişiklik buraya kendiliğinden gelmez; gerekiyorsa bu kopyada ayrıca yapılmalıdır.

## Çalıştırma

```
cd C:\Users\mrvbi\OneDrive\Desktop\projelerim\stajotomasyonu\stajotomasyonu
dotnet run --project src/StajOtomasyonu.Eem
```

Adres: **http://localhost:5027** · Veritabanı: LocalDB `StajOtomasyonuEemDb` (ilk açılışta kendiliğinden kurulur).
Teknoloji Fakültesi giriş sayfası Bilgisayar Mühendisliği uygulamasındadır (http://localhost:5026); iki uygulama
aynı anda çalıştırılabilir. Çerezleri ayrı olduğu için iki sistemde farklı hesaplarla oturum açılabilir.

Docker ile ikisi birlikte:

```
docker compose -f docker-compose.yml -f docker-compose.eem.yml up -d --build
```

## Demo hesaplar (şifre: `Staj123!`)

| Rol | Ad | E-posta |
|---|---|---|
| Komisyon Başkanı | Doç. Dr. Mehmet Akif ŞAHMAN | komisyon.baskani@eem.example |
| Komisyon Üyesi | Dr. Öğr. Üyesi Osman ÖZER | komisyon.uye1@eem.example |
| Komisyon Üyesi | Öğr. Gör. Dr. Enes YÜCEL | komisyon.uye2@eem.example |
| Bölüm Başkanı | (birim hesabı) | eem.bolumbaskani@selcuk.edu.tr |
| KPTO | (birim hesabı) | kpto@selcuk.edu.tr |
| İşyeri Sorumlusu | Kemal Aksoy · Mevlana Enerji | muhendis@mevlanaenerji.example |
| İşyeri Sorumlusu | Seda Yılmaz · Anadolu Elektronik | muhendis@anadoluelektronik.example |
| İşyeri Sorumlusu | Burcu Şen · Ege Haberleşme | muhendis@egehaberlesme.example |
| Öğrenci | Zeynep Arslan (Staj 1 başarılı) | 233302047@ogr.selcuk.edu.tr |
| Öğrenci | Mert Kaya (Staj 1 sürüyor, izin talebi var) | 233302015@ogr.selcuk.edu.tr |
| Öğrenci | Elif Çelik (2027 yaz başvurusu incelemede) | 233302033@ogr.selcuk.edu.tr |

Komisyon üyelerinin adları bölüm web sayfasındaki gerçek staj komisyonudur; e-posta adresleri gerçek değildir.
Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. İşyeri sorumlusu onay kodu: `1234` (appsettings `SorumluKodu`).

## Bilgisayar Mühendisliği kopyasından farkları

- Bölüm adı, giriş sayfası, anasayfadaki staj süreci ve komisyon/görüşme saatleri kartı.
- Firma faaliyet alanları: Elektrik ve Enerji, Elektronik ve Gömülü Sistemler, Otomasyon ve Kontrol,
  Haberleşme, İşletmenin Elektrik-Elektronik Birimi.
- Sorumlunun mezun olabileceği bölümler: Elektrik-Elektronik, Elektrik, Elektronik ve Haberleşme,
  Kontrol ve Otomasyon, Enerji Sistemleri, Mekatronik Mühendisliği.
- **Form-4** bölümün formuna (TF-EEM-SF-04) göre 7 kriterlidir; ölçek "Çok yetersiz … Çok iyi".
- Belgeler bölüm web sayfasındaki staj dokümanlarıdır (`Belgeler/`): yönerge, 2026 staj süreci, Form 1-4, Form 16,
  staj iptal dilekçesi, rapor kapağı ve iç sayfa, önerilen firma listesi.
- Dönem takvimi bölüm sürecine göre: Form-2 + SPAS son tarihi 1 Haziran, sonuçlar 10 Haziran, yaz stajı ~21-22 Haziran,
  rapor güz döneminin 2. haftası sonuna kadar.
- Öğrenci numarası öneki `233302` (Sistem Ayarları'ndan değiştirilebilir).
- Ayrı çerez adları (`StajOtomasyonu.Eem.*`) ve veri koruma uygulama adı: iki sistemin oturumları karışmaz.

Kaynak: https://selcuk.edu.tr/birim/sayfa/6467/staj-dokumanlari-2751
