# Staj Otomasyon Sistemi

Selçuk Üniversitesi Teknoloji Fakültesi Bilgisayar Mühendisliği Bölümü için hazırlanmış staj otomasyonu.

Sistemde beş panel bulunur (komisyon, öğrenci, KPTO, işyeri sorumlusu, bölüm başkanı). Her panelde şu işlemler yapılır:

- **Bölüm başkanı:** tüm sistemi **salt okunur** izler. Genel bakışta başarı oranları, bekleyen işler ve gecikmiş işlemler (SGK, inceleme, değerlendirme, defter onayı, itiraz); ayrıca tüm stajlar ve staj dosyaları, **staj arşivi**, **işlem geçmişi**, öğrenciler ve mezuniyet durumu, SGK takibi (KPTO'nun zamanında giriş oranı dahil), staj yerlerinin (firmaların) başarı oranı ve Form 4 puanları, komisyon üyelerinin karar sayıları ve ortalama inceleme süresi, işyeri sorumlularının defter onay süreleri ve dönem istatistikleri. Tüm raporlar Excel'e aktarılabilir. Hesabı komisyon **Yönetim → Bölüm Başkanı** sayfasından açar.

- **Öğrenci:** kendi hesabını açar (e-posta doğrulamalı), firma havuzundan staj yeri bulur, başvuru yapar, evrak yükler, staj defterini doldurur ve sonucunu görür.
- **Staj komisyonu:** başvuruları ve firmaların uygunluğunu onaylar (onaylanan başvuru **KPTO'ya gönderilir**), stajları değerlendirir, itirazları sonuçlandırır, başarılı stajları Excel'e kaydeder, **staj arşivini** ve **işlem geçmişini** inceler. Bölümde ayrı bir sekreter yoktur; dönem, kullanıcı, firma, duyuru, belge ve sistem ayarlarını da komisyon **Yönetim** menüsünden yapar.
- **KPTO:** tüm sigorta işlemleri KPTO'dadır. Komisyonun gönderdiği stajyerlerin SGK işe giriş ve işten ayrılış bildirgelerini işler, öğrencilerin sonradan yaptığı düzenlemeleri ve izin uzatmalarını görür, staj ücreti dekontlarını kontrol eder.
- **İşyeri sorumlusu (mühendis):** staj ilanı yayınlar, staj defteri günlerini onaylar ve değerlendirme formunu (Form 4) doldurur.

**Teknolojiler:** ASP.NET Core 9 MVC, Entity Framework Core 9, MSSQL, Bootstrap 5

---

## Hızlı kurulum (3 adım)

Bilgisayarda yalnızca **[Docker Desktop](https://www.docker.com/products/docker-desktop/)** kurulu ve **açık** olmalıdır. Başka bir şey (SQL Server, .NET, ayar dosyası) kurmak gerekmez.

1. Terminali (PowerShell) açın ve projeyi indirin:
   ```bash
   git clone https://github.com/mrvebb/stajotomasyonu.git
   cd stajotomasyonu
   ```
   Git kurulu değilse GitHub sayfasında **Code → Download ZIP** ile indirip klasörü açın, klasörün içinde terminal açın.
2. Sistemi başlatın:
   ```bash
   docker compose up -d --build
   ```
   İlk açılış birkaç dakika sürer (SQL Server ve .NET imajları indirilir, veritabanı ve demo verisi oluşturulur).
3. Tarayıcıda **http://localhost:5026** adresini açın. Giriş sayfasındaki **"Demo Hesaplar"** listesinden bir hesaba tıklayın. Tüm demo hesapların şifresi **`Staj123!`** ([hesap listesi](#demo-hesaplar)).

Kapatmak için: `docker compose down`

---

## 1. Docker ile çalıştırma (sunum için önerilen)

Gereksinim: [Docker Desktop](https://www.docker.com/products/docker-desktop/). Başka bir şey kurmak gerekmez.

```bash
docker compose up -d --build
```

Ardından tarayıcıda **http://localhost:5026** adresini açın.

İlk açılışta veritabanı tabloları ve demo verisi kendiliğinden oluşturulur.

Windows'ta aynı işi yapan bir script de var: **`docker-baslat.bat`** dosyasına çift tıklamanız yeterli.

| Komut | Ne yapar |
|---|---|
| `docker compose up -d --build` | Sistemi derler ve başlatır |
| `docker compose logs -f web` | Uygulama loglarını gösterir |
| `docker compose down` | Sistemi durdurur. Veriler korunur. |
| `docker compose down -v` | Sistemi durdurur ve **veritabanını sıfırlar**. Demo verisi bir sonraki açılışta yeniden yüklenir. |

### İnternetsiz sunum bilgisayarı

1. Sunumdan önce, internet olan bilgisayarda `docker-imajlari-kaydet.bat` dosyasını çalıştırın. Bu script `staj-imajlari.tar` dosyasını oluşturur.
2. Proje klasörünü bu dosyayla birlikte sunum bilgisayarına kopyalayın.
3. Sunum bilgisayarında `docker-baslat.bat` dosyasını çalıştırın. İmajlar dosyadan yüklenir, internet gerekmez.

### Veritabanını sunumda göstermek

SSMS veya Azure Data Studio ile şu bilgilerle bağlanın:

- Sunucu: `localhost,14330`
- Kullanıcı: `sa`
- Şifre: `.env` dosyasındaki `SA_SIFRE` değeri; `.env` yoksa `Staj.Otomasyon2026!`

---

## 2. Docker olmadan çalıştırma (geliştirme)

Gereksinimler: .NET 9 SDK ve SQL Server LocalDB. LocalDB, Visual Studio ile birlikte kurulur.

```bash
dotnet run --project src/StajOtomasyonu.Web
```

Adres: **http://localhost:5026**

Visual Studio kullanıyorsanız `StajOtomasyonu.sln` dosyasını açın ve F5'e basın.

---

## Demo hesaplar

Tüm demo hesapların şifresi aynıdır: **`Staj123!`**

Giriş sayfasındaki "Demo Hesaplar" listesinde bir isme tıklayınca bilgiler forma yazılır.

| Rol | Kişi | E-posta | Demo durumu |
|---|---|---|---|
| Bölüm başkanı (salt okunur) | Bölüm Başkanı (birim hesabı) | bolum.baskani@selcuk.edu.tr | Tüm stajlar, SGK, firmalar, komisyon ve sorumlu raporları |
| KPTO | KPTO | kpto@selcuk.edu.tr | Emre'nin Staj 2 SGK girişi bekliyor (onaydan sonra düzenlendi), Emre'nin dekontu kontrol bekliyor |
| Komisyon başkanı (yönetim işlemleri de) | Doç. Dr. Onur İNAN | onur.inan@selcuk.edu.tr | Bursa'daki firma uygunluk kararı bekliyor |
| Komisyon üyesi | Arş. Gör. Yusuf ERYEŞİL | yusuf.eryesil@selcuk.edu.tr | – |
| İşyeri sorumlusu | Burak Öztürk | muhendis@konyayazilim.example | Merve'nin Staj 1 sorumlusu (tamamlandı) |
| İşyeri sorumlusu | Elif Şahin | muhendis@baskentbilisim.example | Emre'nin stajları; son 3 defter günü onay bekliyor |
| Öğrenci | Merve Biçer | 233301047@ogr.selcuk.edu.tr | Staj 1 başarılı, tüm defter günleri e-imzalı; Staj 2 başvurusu yapabilir |
| Öğrenci | Emre Yıldız | 233301012@ogr.selcuk.edu.tr | Staj 1 sürüyor; Staj 2 aynı firmada farklı departmanda arka arkaya onaylı |
| İşyeri sorumlusu | Mehmet Demir | muhendis@egeag.example | Ahmet'in Staj 2 sorumlusu (2017, İzmir) |
| Mezun öğrenci | Zeynep Arslan | 223301058@ogr.selcuk.edu.tr | 2025 mezunu; Staj 1 (2024) ve Staj 2 (2025) arşivde, hesabı salt okunur |
| Mezun öğrenci | Ahmet Kaya | 123301015@ogr.selcuk.edu.tr | 2018 mezunu; 10 yıl önceki stajlar (2016, 2017) arşivde |

Demo staj defterlerinin her günü, öğrencinin departmanına uygun 2-3 paragraflık gerçekçi bir metinle doldurulmuştur (yazılım, mobil, siber güvenlik, ağ yönetimi).

Bölümün öğrenci numaraları 9 hanelidir: ilk 2 hane giriş yılı (ör. 24 = 2024), ardından bölüm kodu **3301**, sonra sıra numarası (ör. 243301001). Giriş yılı serbesttir; bölüm kodu **Sistem Ayarları → BolumKodu** alanından değiştirilebilir; hem öğrencinin kendi kaydında hem komisyonun öğrenci eklemesinde kontrol edilir.

Demo verisinde 6 firma vardır (Konya, Ankara, İzmir, İstanbul, Bursa; biri Selçuk Üniversitesi Bilgi İşlem Daire Başkanlığı). Bursa'daki firma komisyonun uygunluk kararını bekler; diğerleri uygundur.

Öğrenci e-postaları her zaman **öğrenci numarası@ogr.selcuk.edu.tr** biçimindedir. Komisyon öğrenci eklerken e-posta numaradan otomatik üretilir. Demo öğrencilerin T.C. Kimlik numaraları gerçek değildir; algoritmaya uygun olarak üretilmiş örneklerdir.

## Dosyalar (yönerge ve formlar)

Anasayfadaki **Dosyalar** bölümünde şunlar bulunur ve giriş yapmadan indirilebilir:

- Yönerge, uygulama esasları, akış diyagramı, rehber ve sıkça sorulan sorular.
- Form şablonları ve rapor şablonları.
- Kurgusal bir öğrenciyle hazırlanmış **staj defteri (rapor) örneği**.

İlk kurulumda bu dosyalar `src/StajOtomasyonu.Web/Belgeler/` klasöründen otomatik eklenir. Sonrasında komisyon belgeleri **Belgeler ve Formlar** sayfasından yönetir:

- yeni belge yükleme,
- belgenin yeni sürümünü yükleme,
- ad, kategori ve sıra değiştirme,
- yayından kaldırma ve silme.

## İşyeri sorumlusunun e-imzası

İşyeri sorumlusu defter günlerini ve Form 4'ü onaylarken **sorumlu kodunu** girer. Sorumlu kodu e-imza yerine geçer:

1. Sorumlu, defter onay ekranında devam durumunu (geldi / izinli / raporlu / gelmedi) seçer ve sorumlu kodunu yazar. Birden fazla gün için "Tümünü Onayla" kullanılır.
2. Kod doğruysa gün onaylanır ve her gün için bir **e-imza kaydı** ile kısa bir **onay kodu** (`XXXX-XXXX-XXXX-XXXX`) oluşur. Kod yanlışsa onay verilmez.
3. Onaylanan gün, staj defterinde, rapor çıktısında ve PDF'te **"İş yeri tarafından incelendi ve onaylandı."** ifadesiyle ve imzalayanın **adı, unvanı ve imza tarihiyle** gösterilir.

Sorumlu kodu `appsettings.json` dosyasındaki `SorumluKodu` alanında tutulur (demo: **1234**). Kullanılan her kodun özeti ve zamanı **OnayKodlari** tablosuna yazılır, e-imza kaydı bu kayda bağlanır.

> Sistemde e-postayla gönderilen tek kullanımlık doğrulama kodu altyapısı da hazırdır (10 dakika geçerlilik, 5 deneme hakkı); bölümün kararıyla sabit sorumlu kodu kullanılmaktadır.

Her onayda sistem iki şey üretir:

- **İçerik özeti (SHA-256):** Onaylanan günlük özetin ve yüklenen rapor sayfası dosyasının özeti.
- **İmza değeri (HMAC-SHA256):** Bu özet, sorumlu, zaman ve kayıt bilgisi birlikte sunucunun gizli anahtarıyla imzalanır.

Rapor çıktısındaki her sayfada imza kodu (`XXXX-XXXX-XXXX-XXXX`) yer alır. **/EImza/Dogrula** sayfasından, giriş yapmadan, iki şey kontrol edilebilir:

- İmzayı kimin, ne zaman attığı.
- Belgenin imzadan sonra değişip değişmediği.

Gizli anahtar veritabanında değil, `App_Data/anahtarlar/eimza.key` dosyasında tutulur. Docker'da bu klasör kalıcı bir volume'dür.

> Not: Bu, sistem içi bir elektronik onaydır. 5070 sayılı Elektronik İmza Kanunu kapsamındaki nitelikli elektronik imza (e-imza kartı) değildir. Raporun ıslak imzalı ve kaşeli nüshası yönergeye uygun olarak ayrıca teslim edilir.

## Anket, dönemsiz staj ve sigorta uzatma

- **İş yeri anketi:** Stajı biten öğrenci iş yerini 4 soruda 1-5 arası puanlar, isterse görüş yazar. İş yeri sonuçları göremez. Komisyon ve bölüm başkanı isimli, diğer öğrenciler Kurum Havuzu'nda ve başvuru formunda isimsiz görür.
- **Tarih sınırları:** Başvuru formundaki takvimde yalnızca döneme ve iş günü sayısına (en az 20, en fazla 30) uyan tarihler seçilebilir.
- **Dönem beklemeden staj:** Alttan devam zorunluluğu olan dersi bulunmayan 4. sınıf öğrencisi bunu beyan edip transkriptini yükler; dönem seçmeden istediği tarihte staja başlar. Başvuru yine en az 4 hafta önce yapılır. Beyanı komisyon transkriptten kontrol eder.
- **Tek başvuru:** Aynı staj aşaması için aynı anda tek başvuru olabilir. Yenisi, önceki başvuru komisyonca reddedilirse (ya da staj iptal edilir veya başarısız sayılırsa) yapılır.
- **Sigorta uzatma:** KPTO, nedenini yazarak sigorta bitişine en fazla 60 takvim günü ekler. Staj tarihleri, iş günü sayısı ve defter değişmez.

## Excel'den öğrenci ekleme

Komisyon, **Öğrenciler → Excel'den Ekle** sayfasından `.xlsx` listesini yükler; hesaplar kendiliğinden açılır. Boş şablon aynı sayfadadır.

- Zorunlu sütunlar: Öğrenci No, Ad, Soyad, T.C. Kimlik No, Sınıf. Tamamlanan Yarıyıl ve Telefon isteğe bağlıdır.
- Hatalı satırlar nedeniyle birlikte listelenir, kayıtlı öğrenciler değiştirilmez.
- Geçici şifreler yalnızca sonuç sayfasında gösterilir ve oradan Excel olarak indirilir. Öğrenci ilk girişte şifresini değiştirir.

## Öğrenci kaydı ve e-posta doğrulama

Giriş sayfasındaki **Öğrenci Kaydı** bağlantısıyla öğrenci kendi hesabını açar:

1. Ad, soyad, öğrenci no, T.C. Kimlik No, sınıf, tamamlanan yarıyıl ve şifresini girer. Numara 9 haneli olmalı ve giriş yılından sonra bölüm kodu **3301** gelmelidir (ör. 243301001); T.C. Kimlik No algoritmayla kontrol edilir.
2. Sistem hesabı **doğrulanmamış** olarak açar ve **numara@ogr.selcuk.edu.tr** adresine 6 haneli bir kod gönderir.
3. Öğrenci kodu girene kadar giriş yapamaz. Kod **15 dakika** geçerlidir, **5 hatalı denemeden** sonra iptal olur, yeni kod **60 saniyede bir** istenebilir.
4. Kod doğrulanınca öğrenci paneline girer ve staj komisyonuna "Yeni öğrenci kaydı" bildirimi gider (sınıf/yarıyıl beyanını kontrol etmesi için).

Kod veritabanına açık yazılmaz, şifreler gibi özeti saklanır. Aynı IP adresinden 10 dakikada en fazla 10 kayıt/kod isteği yapılabilir.

### E-posta sunucusu (SMTP)

`appsettings.json` içindeki `Eposta` bölümü ya da Docker'da `.env` dosyası:

```
SMTP_SUNUCU=smtp.selcuk.edu.tr
SMTP_PORT=587
SMTP_KULLANICI=staj@selcuk.edu.tr
SMTP_SIFRE=...
SMTP_GONDEREN=staj@selcuk.edu.tr
```

SMTP tanımlı değilse e-postalar gönderilmez, `App_Data/postakutusu/` klasörüne `.eml` dosyası olarak yazılır. **Demo modunda** kod ayrıca doğrulama ekranında gösterilir; böylece sunumda internet ve e-posta hesabı olmadan kayıt akışı canlı gösterilebilir.

## Üniversite hesabıyla giriş (SSO)

Sistem OpenID Connect ile üniversite hesabından girişe hazırdır, varsayılan olarak **kapalıdır**. Bilgi İşlem Daire Başkanlığı uygulamayı kimlik sağlayıcıya (ör. Microsoft Entra ID veya OBS SSO) kaydedip şu bilgileri verdiğinde açılır:

```json
"Sso": {
  "Etkin": true,
  "Ad": "Selçuk Üniversitesi hesabı",
  "Authority": "https://login.microsoftonline.com/<kiracı-id>/v2.0",
  "ClientId": "...",
  "ClientSecret": "..."
}
```

Geri dönüş adresi: `https://<sunucu>/signin-sso`. Kimlik sağlayıcıdan gelen e-posta sistemdeki hesapla eşleştirilir; üniversite hesabıyla giriş e-postayı da doğrulanmış sayar. SSO için sunucunun HTTPS ile yayında olması gerekir.

## SGK işe giriş ve işten ayrılış

Zorunlu stajda öğrencinin iş kazası ve meslek hastalığı sigortasını üniversite yapar. Tüm sigorta işlemleri **KPTO**'dadır: bildirgeleri KPTO personeli SGK E-Bildirge sisteminden verir; sistem bu işi takip eder. Komisyon durumu yalnızca görür; SGK yetkisi verilmez.

1. Komisyon başvuruyu onaylayınca başvurunun durumu **"KPTO'ya Gönderildi"** olur ve staj KPTO'nun **"İşe giriş yapılacak"** listesine düşer ve bildirim gider. Listede öğrencinin T.C. Kimlik No'su, staj tarihleri ve firması yer alır.
2. SGK sorumlusu bildirgeyi verdikten sonra sigorta başlangıç tarihini, isteğe bağlı belge numarasını ve bildirge PDF'ini işler. PDF öğrencinin "SGK İşe Giriş Bildirgesi" evrakı olarak eklenir; öğrenciye "SGK işe girişiniz yapıldı" bildirimi gider. Öğrencinin ayrıca belge yüklemesi gerekmez.
3. Staj bitince veya iptal edilince kayıt **"Çıkışı yapılacak"** olur; ayrılış tarihi işlenince kapanır. İptal edilen ve girişi yapılmış stajlar için KPTO'ya ayrıca bildirim gider.
4. Başlangıcına **3 gün** kalmış ve girişi yapılmamış stajlar ile süresi yaklaşan çıkışlar için KPTO'ya günde en fazla bir hatırlatma gider. Süreler **Sistem Ayarları**'ndaki `SgkHatirlatmaGun` ve `SgkCikisSuresiGun` alanlarından değiştirilebilir.

KPTO hesabını komisyon **Yönetim → KPTO Personeli** sayfasından açar. Bu hesap yalnızca KPTO panelini (sigorta ve dekontlar) görür; defterlere ve değerlendirmelere erişemez.

> SGK'ya doğrudan (otomatik) bağlantı yoktur: SGK'nın işveren web servisleri üniversitenin işyeri sicil bilgileri ve kurumsal izin gerektirir; ileride Bilgi İşlem ile birlikte eklenebilir.

## Gönderimden sonra düzenleme

Öğrenci başvurusunu komisyona gönderdikten sonra da (durum **Gönderildi** veya **KPTO'ya Gönderildi** iken, staj başlamadan) **Başvuruyu Düzenle** ile tarih, departman, staj türü, işyeri sorumlusu ve Form 2/SPAS dosyalarını değiştirebilir. Dönem, aşama ve firma değiştirilemez.

- Her düzenleme "eski → yeni" olarak kaydedilir ve başvuru detayındaki **Düzenleme ve İzin Geçmişi** kartında görünür.
- Komisyona bildirim gider. Başvuru KPTO'ya gönderilmişse KPTO'ya ve işyeri sorumlusuna da bildirim gider; KPTO listesinde satır **Düzenlendi** etiketiyle gösterilir.

## Hastalık / izin günleri

Staj devam ederken öğrenci başvuru sayfasındaki **Hastalık / İzin Bildir** bölümünden izin türünü (hastalık / mazeret), ilk izinli günü ve iş günü sayısını girer. Hastalık izninde sağlık raporu yüklemek zorunludur.

- İzinli iş günü sayısı kadar staj **sonuna eklenir** (ör. 3 gün izin → bitiş 3 iş günü ileri kayar; hafta sonu ve tatiller atlanır). Yapılması gereken staj günü (20) değişmez.
- İzinli günler defterde "raporlu/izinli" olarak işaretlenir ve işyeri sorumlusunun onayına düşer.
- Komisyona (hocaya), işyeri sorumlusuna ve sigorta bitişi değiştiği için KPTO'ya bildirim gider. Uzayan staj, öğrencinin sonraki stajıyla çakışırsa uyarı verilir.
- **Resmi tatiller izinli gün sayılır:** o gün staj yapılmaz, defterde doldurulamaz (listede "Resmi tatil · izinli" olarak görünür) ve staj gününe sayılmaz. Komisyon staj onaylandıktan sonra yeni bir tatil eklerse (ör. dini bayram), o güne denk gelen stajların bitişi otomatik olarak 1 iş günü uzar; öğrenci, işyeri sorumlusu ve gerekiyorsa KPTO bilgilendirilir. Tatil silinirse uzatılmış bitişler otomatik kısaltılmaz.

## Staj ücreti dekontu

Komisyon onayından sonra öğrenci, başvuru sayfasındaki **Staj Ücreti** bölümünden işyerinden staj ücreti alıp almadığını belirtir (rapor teslimi için zorunlu).

- **Alıyorsa:** KPTO'ya "Ücretli staj bildirimi" gider. Öğrenci staj başladıktan sonra her ödemenin banka dekontunu **Staj Ücreti Dekontu** olarak yükler; her dekont KPTO'ya bildirilir. En az bir geçerli dekont yüklenmeden rapor teslim edilemez.
- **Almıyorsa:** dekont istenmez, dekont yükleme seçeneği çıkmaz.

KPTO **Staj Ücreti Dekontları** sayfasından dekontları onaylar veya gerekçeyle reddeder (ret öğrenciye bildirilir); "Ücretli, dekont yüklemedi" sekmesinde dekontu beklenen öğrencileri görür.

## Başarılı stajların Excel'e kaydı

Komisyon **Yıllara Göre Takip** sayfasındaki **Başarılı Olanları Excel'e Kaydet** düğmesiyle seçili yıl/dönem/aşamadaki başarılı stajları (öğrenci no, ad, T.C., firma, dönem, tarihler, kabul edilen gün, izinli gün, sonuç tarihi) Excel'de açılan bir dosya olarak indirir.

## Staj süresi ve dönem kuralları

- Bir staj **en az 20, en fazla 30 iş günü** olmalıdır. Pazar günleri ve resmi tatiller sayılmaz. Sınırlar **Sistem Ayarları**'ndaki `Staj1GunSayisi`, `Staj2GunSayisi` ve `StajMaxGun` alanlarından değiştirilebilir.
- Başvuru formunda tarih seçilince iş günü hemen hesaplanır. Sınır aşılırsa veya staj dönemin staj aralığına sığmıyorsa uyarı çıkar; başvuru kaydedilemez ve gönderilemez.
- Staj aralığını ve son tarihleri **komisyon** belirler (**Yönetim → Akademik Dönemler**). Dönem açılırken sistem, son başvuru tarihinde başvuran öğrencinin bile en az bir stajı aralığın içinde bitirebileceğini kontrol eder. Sığmıyorsa dönem kaydedilmez ve hangi tarihin değişmesi gerektiği açıklanır.

## Staj defterinin gönderilmesi ve rapor çıktısı

- Öğrenci staj defterini **"Staj Defterini Komisyona Gönder"** düğmesiyle gönderir. Açılan pencerede defterin **ön izlemesi** bağlantısı ve "Staj defterimin ön izlemesini inceledim" onay kutusu vardır. Kutu işaretlenmeden gönderim yapılamaz; bu kontrol sunucuda da yapılır.
- Gönderimden sonra öğrenci, "Staj defteriniz … tarihinde komisyona gönderildi" bilgisini görür.
- Rapor çıktısı sayfasında iki düğme vardır: **Yazdır** (tarayıcının yazdırma penceresi) ve **PDF olarak indir**. PDF; kapak, iş yeri sayfası ve her gün için ayrı bir sayfa içerir (başlık tablosu, çalışma konusu, iki yana yaslı metin, ekler ve e-imza kutusu). PDF, QuestPDF kütüphanesiyle sunucuda üretilir.

## Filtreler

Komisyonun **Başvuru İnceleme** ve **Yıllara Göre Takip** sayfalarında, Bölüm Başkanının **Stajlar** sayfasında ve **Staj Arşivi**'nde kayıtlar şunlara göre filtrelenir:

- öğrenci (ad, soyad veya numara),
- şehir (81 il ve yurt dışı şehirleri),
- staj yapılan kurum,
- kurum türü (**Özel / Devlet / Üniversite**),
- akademik yıl ve dönem (dönem listesi seçilen yıla göre süzülür).

## Staj arşivi

İşlemi tamamlanan stajlar (Başarılı, Başarısız, İptal) kendiliğinden **Staj Arşivi**'ne geçer. Arşiv akademik yıllara göre gruplanır; öğrenci, yıl, şehir, kurum, kurum türü ve sonuca göre filtrelenir. Arşivdeki her stajın evrakları, defteri ve raporu açılabilir. 10 yıl öncesine ait kayıtlar da erişilebilir (demo: Ahmet Kaya, 2016 ve 2017). Arşiv komisyonda ve Bölüm Başkanı panelinde bulunur.

## İşlem geçmişi

Sistemde veri değiştiren her işlem ve her giriş denemesi (başarılı / hatalı) arka planda **IslemKayitlari** tablosuna yazılır:

- işlemi yapan kişinin adı ve e-postası,
- rolü (öğrenci, iş yeri sorumlusu, komisyon, KPTO, bölüm başkanı),
- tarih ve saat,
- IP adresi,
- yapılan işlem ve ilgili staj.

Kayıtlar Komisyon (**Yönetim → İşlem Geçmişi**) ve Bölüm Başkanı panelinden kişi, rol, işlem, IP ve tarihe göre filtrelenip Excel'e aktarılabilir. Her staj dosyasında ayrıca **"Bu staj dosyasının geçmişi"** kartı bulunur. Hata veren işlemler kaydedilmez.

> Demo veritabanındaki ~590 örnek kayıt (Kaynak = "Demo") demo stajların tarihlerinden üretilmiştir; IP adresleri örnektir. Uygulama yerelde çalışırken gerçek kayıtlarda IP her zaman 127.0.0.1 görünür.

## Mezun öğrenciler

Komisyon öğrenci formundan öğrenciyi **mezun** olarak işaretler. Mezun öğrenci hesabına giriş yaparak geçmiş stajlarını, defterlerini, evraklarını ve sonuçlarını görebilir; hesabı **salt okunurdur**, yeni işlem yapamaz. Her öğrenci (mezun olsun ya da olmasın) yalnızca kendi kayıtlarını görebilir; başka bir öğrencinin dosyasına erişim engellenir.

## Yazım standardı

Ekranlardaki metinler tek tiptir: iş yeri için görünen metinlerde "İş yeri" ve "Kurum" kullanılır, kişi adları "Ahmet Yılmaz" biçimindedir (girilen ad ne olursa olsun bu biçime çevrilir). Önceden kaydedilmiş veriler uygulama açılırken bir kez bu standarda getirilir.

## Firma havuzu ve staj ilanları

- Öğrenci panelindeki **Kurum Havuzu ve İlanlar** sayfasında komisyonun **uygun** bulduğu firmalar listelenir: şehir, faaliyet alanı, bölümden kaç stajyer aldığı ve açık ilanları ile.
- Öğrenci bir firmadan veya ilandan **"başvuru hazırla"** dediğinde başvuru formu firma ve departmanla dolu açılır.
- İşyeri sorumlusu **Staj İlanlarım** sayfasından firması adına ilan yayınlar (başlık, departman, kontenjan, son başvuru tarihi). Firma henüz uygun bulunmadıysa ilan, firma onaylanana kadar öğrencilere görünmez.

## İstatistik ve raporlar

Komisyon panelindeki **İstatistik ve Raporlar** sayfası (akademik yıla göre filtrelenir):

- dönem bazında başvuru, sonuçlanan, başarılı / başarısız sayıları ve başarı oranı,
- en çok stajyer alan 10 firma,
- şehirlere ve faaliyet alanına göre dağılım.

**Excel'e Aktar** ile tüm tablolar tek dosyada indirilir; bölüm faaliyet raporu ve MÜDEK öz değerlendirme raporunda doğrudan kullanılabilir.

## Mezuniyet kontrolü

**Mezuniyet Kontrolü** sayfasında her öğrenci için Staj 1 ve Staj 2'nin durumu, kabul edilen gün sayıları ve iki stajın da tamamlanıp tamamlanmadığı tek satırda görünür. Staj sonucu geçti (Başarılı) veya kaldı (Başarısız) şeklindedir; bir aşama ancak o aşamada başarılı bir staj varsa tamamlanmış sayılır. Liste filtrelenip **öğrenci işlerine Excel olarak** aktarılabilir.

## Mobil uyum

Öğrenciler defteri çoğunlukla telefondan doldurduğu için defter gün listesi, istatistik ve mezuniyet tabloları telefonda yatay kaydırma yerine **satır başına kart** olarak gösterilir. Defter formunda dokunma alanları büyütüldü, kaydet düğmesi tam genişliktedir ve iOS'ta alanlara dokununca sayfa yakınlaşmaz.

## Otomatik testler

`tests/StajOtomasyonu.Tests` projesinde iş kuralları için 167 birim testi vardır:

- iş günü hesabı (Pazar, Cumartesi, resmi tatil, bitiş tarihi),
- Staj 1 → Staj 2 kuralı (arka arkaya staj ve 6 yarıyıl şartı dahil), aynı aşama için ikinci başvuru, aynı firmada aynı departman,
- 4 hafta kuralı (ve ayardan değiştirildiğinde yeni değerin uygulanması), en az 20 / en fazla 30 iş günü, 4 yarıyıl, dönem tutarlılığı,
- öğrenci numarası (giriş yılı + bölüm kodu), T.C. Kimlik No ve şifre kuralları,
- e-posta doğrulama kodu (süre, deneme hakkı, tek kullanımlık olması, tekrar gönderim beklemesi),
- işyeri sorumlusunun onay kodu (veritabanındaki son kodla eşleştirme, tek kullanımlık olması, süre ve deneme hakkı),
- mezuniyet hesabı,
- SGK giriş/çıkış kuralları ve hatırlatma servisi,
- işlem geçmişi filtreleri, arşiv ve akademik yıl / şehir listeleri,
- yazım standardı ve demo staj defteri metinleri.

```bash
dotnet test
```

Yönergede bir değişiklik yapıldığında testler çalıştırılarak hiçbir kuralın sessizce bozulmadığı görülür.

## Staj süreci (sistemdeki akış)

1. **Öğrenci** yeni başvuru oluşturur. Bu adımda sistem şunları otomatik kontrol eder:
   - Staj 1 için en az 4 yarıyıl (2. sınıf sonu), Staj 2 için en az 6 yarıyıl (3. sınıf sonu) tamamlanmış mı?
   - Staj 2 için Staj 1 komisyonca onaylanmış mı ve Staj 2, Staj 1 bittikten sonra mı başlıyor? (İki staj arka arkaya yapılabilir.)
   - Staj en az 20, en fazla 30 iş günü mü? Pazar günleri ve resmi tatiller sayılmaz.
   - Staj tarihleri dönemin staj aralığında mı?
   - Aynı firmada ikinci staj farklı bir departmanda mı?
   - Stajlardan yalnızca biri mi üniversite kurumunda yapılıyor?
   - Başvuru, staj başlangıcından en az 4 hafta önce yapılıyor mu?
2. Öğrenci Form 2 ve SPAS belgesini yükler. Ders döneminde staj yapacaksa transkriptini de yükler. Ardından başvuruyu **komisyona gönderir**.
3. **Komisyon** iki karar verir:
   - Firmanın staj yeri olarak uygunluğu.
   - Başvurunun sonucu: onay, "evrak eksik" ya da ret.
4. Onaylanan başvuru **KPTO'ya gönderilir**; KPTO SGK işe giriş bildirgesini verip sisteme işler; öğrenci staja başladığı gün stajı başlatır.
5. Öğrenci **staj defterini** her gün doldurur:
   - O günün sayfasını bölümün **Rapor Sayfası** şablonuyla hazırlar ve **PDF** olarak yükler.
   - Sisteme kısa bir **günlük özet** yazar.

   **İşyeri sorumlusu** her günü sorumlu koduyla **e-imza** ile onaylar ya da düzeltme ister. Bu günlük onay, Form 3'ün yerine geçer.
6. Staj bitince sorumlu **Form 4**'ü doldurur. Bu form gizlidir; öğrenci göremez.
7. Öğrenci rapor çıktısını alır (**Yazdır** veya **PDF olarak indir**) ve her sayfayı işyerine imzalatıp kaşeletir. Taranmış raporu yükler, ön izlemeyi onaylayıp **staj defterini komisyona gönderir**.
8. Komisyon **mülakat planlar** ve şu kararlardan birini verir:
   - Başarılı
   - Başarısız
   - Rapor düzeltmesi isteme
9. Başarısız sayılan öğrenci sonuca 7 gün içinde **itiraz** edebilir. Komisyon itirazı yazılı gerekçeyle sonuçlandırır; kabul edilen itirazda staj başarılı sayılır.

Her adımda ilgili kişilere sistem içi bildirim gönderilir. Öğrenci sonucu **Sonuçlarım** sayfasında açıkça görür ("Stajınız kabul edildi" / ret gerekçesiyle). Sonuçlanan staj arşive geçer.

---

## Proje yapısı

```
src/StajOtomasyonu.Web/
├─ Areas/                 Paneller (Komisyon, Admin = komisyonun yönetim sayfaları, Ogrenci, Kpto, Sorumlu)
├─ Controllers/           Ortak sayfalar (Anasayfa, Giriş)
├─ Data/                  DbContext, migration'lar, demo veri
├─ Infrastructure/        Yetki, menü, yardımcı sınıflar
├─ Models/Entities/       Veritabanı tabloları
├─ Models/Enums/          Durum listeleri (Türkçe görünen adlarıyla)
├─ Services/              İş kuralları (iş günü hesabı, e-posta doğrulama, istatistik vb.)
└─ Views/                 Ortak görünümler ve tasarım

tests/StajOtomasyonu.Tests/   İş kuralları için birim testleri (xUnit)
```

## Veritabanında değişiklik yapmak

Entity sınıflarında bir değişiklik yaptıktan sonra yeni bir migration oluşturun:

```bash
dotnet tool restore
dotnet ef migrations add DegisiklikAdi -p src/StajOtomasyonu.Web -o Data/Migrations
```

Uygulama bir sonraki açılışta migration'ı kendisi uygular.
