using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// Demo öğrencilerinin staj defteri metinleri. Her staj, öğrencinin departmanına ve staj yılına uygun ayrı bir
// çalışma konusu anlatır; her gün staj defteri biçiminde (birinci tekil şahıs, geçmiş zaman) 2-3 paragraftır.
// Açılışta demo günlerinin içeriği bu metinlerle eşitlenir; içerik değişen onaylı günlerin e-imzası aynı sorumlu
// ve aynı imza tarihiyle yeniden hesaplanır, örnek rapor sayfası (PDF) da yeniden üretilir.
public static partial class DefterMetinleri
{
    private static (string Konu, string Metin) G(string konu, params string[] paragraflar) => (konu, string.Join("\n\n", paragraflar));

    public static (string Konu, string Metin)[]? Bul(string ogrenciNo, StajAsamasi asama) => (ogrenciNo, asama) switch
    {
        ("233301047", StajAsamasi.Staj1) => MerveYazilim,
        ("233301012", StajAsamasi.Staj1) => EmreYazilim,
        ("223301058", StajAsamasi.Staj1) => ZeynepMobil,
        ("223301058", StajAsamasi.Staj2) => ZeynepSiberGuvenlik,
        ("123301015", StajAsamasi.Staj1) => AhmetYazilim,
        ("123301015", StajAsamasi.Staj2) => AhmetAg,
        _ => null
    };

    // Demo verisiyle üretilen örnek rapor sayfası dosyaları (öğrencinin kendi yüklediği dosyalara dokunulmaz)
    public static bool DemoSayfasiMi(string? dosyaAdi) => dosyaAdi?.StartsWith("rapor-sayfasi-") == true;

    public static async Task UygulaAsync(StajDbContext db, EImzaServisi eImza, DosyaServisi dosyalar, RaporPdfServisi pdf)
    {
        string[] ogrenciler = ["233301047", "233301012", "223301058", "123301015"];
        var stajlar = await db.StajBasvurulari
            .Include(b => b.Ogrenci)
            .Include(b => b.DefterGunleri).ThenInclude(g => g.Imza)
            .Where(b => ogrenciler.Contains(b.Ogrenci.OgrenciNo))
            .ToListAsync();

        foreach (var b in stajlar)
        {
            if (Bul(b.Ogrenci.OgrenciNo, b.StajAsamasi) is not { } metinler) continue;
            foreach (var g in b.DefterGunleri.Where(g => g.DevamDurumu != DevamDurumu.Gelmedi))
            {
                var (konu, metin) = metinler[(g.GunNo - 1) % metinler.Length];
                if (g.CalismaKonusu == konu && g.Icerik == metin) continue;

                g.CalismaKonusu = konu;
                g.Icerik = metin;
                if (DemoSayfasiMi(g.SayfaDosyaAdi) && g.SayfaDosyaYolu is { } yol)
                {
                    try
                    {
                        var bayt = pdf.GunSayfasi(g);
                        var tamYol = dosyalar.TamYol(yol);
                        Directory.CreateDirectory(Path.GetDirectoryName(tamYol)!);
                        await File.WriteAllBytesAsync(tamYol, bayt);
                        g.SayfaDosyaBoyutu = bayt.LongLength;
                    }
                    catch (Exception)
                    {
                        // Örnek sayfa üretilemezse (ör. yazı tipi eksik) eski dosya kalır; uygulamanın açılışı engellenmez
                    }
                }

                // İmzalanan içerik değiştiği için imza, aynı sorumlu ve aynı imza tarihiyle yeniden hesaplanır
                if (g.Imza is { } i)
                {
                    var yeni = eImza.Imzala(ImzaBelgeTuru.DefterGunu, g.GunID, i.SorumluID, i.KullaniciID, eImza.DefterGunuOzeti(g),
                        i.IpAdresi, i.TarayiciBilgisi, i.ImzaTarihi);
                    i.IcerikOzeti = yeni.IcerikOzeti;
                    i.ImzaDegeri = yeni.ImzaDegeri;
                    i.KisaKod = yeni.KisaKod;
                }
            }
        }
        await db.SaveChangesAsync();
        await OnayBekleyenGunEkleAsync(db, dosyalar, pdf, stajlar);
    }

    // Sunumda iş yeri sorumlusunun kodla onayı gösterilebilsin diye: Emre'nin devam eden Staj 1 defterinde onay bekleyen
    // gün kalmadıysa, henüz yazılmamış ilk geçmiş iş günü onay bekleyen gün olarak eklenir (staj gün sayısı aşılmaz).
    private static async Task OnayBekleyenGunEkleAsync(StajDbContext db, DosyaServisi dosyalar, RaporPdfServisi pdf, List<StajBasvurusu> stajlar)
    {
        var b = stajlar.FirstOrDefault(s => s.Ogrenci.OgrenciNo == "233301012" && s.StajAsamasi == StajAsamasi.Staj1 && s.Durum == BasvuruDurumu.DevamEdiyor);
        if (b is null || b.DefterGunleri.Any(g => g.SorumluOnayi == GunOnayDurumu.Bekliyor) || Bul(b.Ogrenci.OgrenciNo, b.StajAsamasi) is not { } metinler)
            return;

        var tatiller = (await db.ResmiTatiller.Select(t => t.Tarih).ToListAsync()).ToHashSet();
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var isGunleri = IsGunuHesaplayici.IsGunleri(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller).ToList();
        var yazilan = b.DefterGunleri.Select(g => g.Tarih).ToHashSet();
        var sira = isGunleri.FindIndex(t => t <= bugun && !yazilan.Contains(t));
        if (sira < 0 || sira >= b.ToplamIsGunu) return;

        var tarih = isGunleri[sira];
        var (konu, metin) = metinler[sira % metinler.Length];
        var gun = new StajDefteriGunu
        {
            BasvuruID = b.BasvuruID, GunNo = sira + 1, Tarih = tarih, CalismaKonusu = konu, Icerik = metin,
            DevamDurumu = DevamDurumu.Geldi, SorumluOnayi = GunOnayDurumu.Bekliyor,
            OlusturmaTarihi = DateTime.Now
        };
        try
        {
            var sayfa = await dosyalar.KaydetAsync(pdf.GunSayfasi(gun), $"defter/demo-{b.Ogrenci.OgrenciNo}", $"rapor-sayfasi-{gun.GunNo:00}.pdf");
            gun.SayfaDosyaAdi = sayfa.DosyaAdi;
            gun.SayfaDosyaYolu = sayfa.DosyaYolu;
            gun.SayfaDosyaBoyutu = sayfa.Boyut;
        }
        catch (Exception)
        {
            // Örnek sayfa üretilemezse gün sayfasız eklenmez; uygulamanın açılışı engellenmez
            return;
        }
        db.StajDefteriGunleri.Add(gun);
        await db.SaveChangesAsync();
    }

    // Merve Biçer · Staj 1 · Konya Yazılım Teknolojileri A.Ş. · Yazılım Geliştirme (2026)
    // Bayi sipariş ve stok takip sisteminin .NET Web API + React ile yenilenmesi
    private static readonly (string Konu, string Metin)[] MerveYazilim =
    [
        G("İş yeri tanıtımı ve oryantasyon",
            "Konya Yazılım Teknolojileri A.Ş.'deki stajımın ilk gününde insan kaynakları biriminden şirketin kuruluşu, faaliyet alanları ve organizasyon yapısı hakkında bilgi aldım. Şirket ağırlıklı olarak üretim ve dağıtım firmalarına sipariş, stok ve sevkiyat süreçlerini yöneten kurumsal yazılımlar geliştiriyor. Yazılım geliştirme biriminde arka uç, ön yüz, test ve sistem yönetimi olmak üzere dört ekip bulunuyor.",
            "Staj sorumlum Burak Öztürk beni ekiple tanıştırdı ve staj süresince ekibin yürüttüğü \"Bayi Sipariş ve Stok Takip Sistemi\" yenileme projesinde görev alacağımı söyledi. Eski sistem masaüstü bir uygulama olarak çalışıyor; yeni sürümün ASP.NET Core Web API ve React ile web tabanlı olarak geliştirilmesi planlanıyor.",
            "Günün sonunda bilgi güvenliği ve iş güvenliği eğitimlerini tamamladım, kurumsal e-posta ve VPN hesabım tanımlandı. Şirketin iki haftalık sprintlerle çalıştığını, her sabah 15 dakikalık kısa bir toplantı (daily stand-up) yapıldığını öğrendim."),
        G("Geliştirme ortamının kurulumu ve Git iş akışı",
            "Bugün bilgisayarıma Visual Studio 2022, .NET 8 SDK, SQL Server Developer Edition, Node.js ve Visual Studio Code kurulumlarını yaptım. Ardından şirketin Git sunucusundaki proje deposunu klonlayarak çözümü yerel ortamda derleyip çalıştırdım. Bağlantı dizelerinin kaynak koda yazılmadığını, geliştirici makinesinde \"user secrets\" ile tutulduğunu öğrendim.",
            "Ekibin kullandığı dal stratejisini inceledim: ana dal (main) her zaman yayına hazır tutuluyor, her iş kaydı için \"feature/\" önekiyle ayrı dal açılıyor ve değişiklikler birleştirme isteği (pull request) ile en az bir kişinin onayından sonra ana dala alınıyor. Commit mesajlarının iş kaydı numarasıyla başlaması gerektiği kod standartları dokümanında belirtilmiş.",
            "Denemek amacıyla kendime bir dal açıp README dosyasındaki kurulum adımlarını güncelledim ve ilk birleştirme isteğimi oluşturdum. Sorumlum isteği inceleyerek commit mesajımı standarda uygun hale getirmemi istedi; düzeltmeyi yaptıktan sonra değişiklik ana dala alındı."),
        G("Mevcut sistemin incelenmesi ve gereksinim analizi",
            "Bugün eski masaüstü uygulamayı test ortamında kullanarak bayilerin sipariş oluşturma, stok sorgulama ve sevkiyat takip ekranlarını inceledim. Uygulamanın her işlem için veritabanına doğrudan bağlandığını, iş kurallarının büyük bölümünün form kodlarının içine yazıldığını fark ettim. Bu durum hem bakımı zorlaştırıyor hem de mobil cihazlardan erişimi engelliyor.",
            "Ekibin analist arkadaşıyla birlikte yeni sistemin kullanıcı hikâyelerini (user story) gözden geçirdik. Örneğin \"Bayi olarak stokta olmayan ürünü sipariş edemem; sistem tahmini temin tarihini göstermelidir\" gibi maddeleri kabul kriterleriyle birlikte not aldım. Gereksinimleri işlevsel ve işlevsel olmayan (performans, güvenlik, erişilebilirlik) olarak ikiye ayırdık.",
            "Günün sonunda notlarımı ekip sayfasına aktararak eski sistemdeki ekranlarla yeni sistemde karşılık gelecek API uç noktalarını eşleştiren bir tablo hazırladım. Bu çalışma, projenin kapsamını bütün olarak görmemi sağladı."),
        G("Veritabanı tasarımı",
            "Bugün yeni sistemin veritabanı tasarımı üzerinde çalıştım. Eski veritabanındaki tabloları inceleyerek tekrar eden alanları tespit ettim; örneğin bayi adresinin hem sipariş hem de fatura tablosunda ayrı ayrı tutulduğunu gördüm. Normalizasyon kurallarını uygulayarak Bayi, Ürün, Kategori, Depo, StokHareketi, Sipariş ve SiparişSatırı tablolarından oluşan bir varlık-ilişki (ER) diyagramı çizdim.",
            "Stok miktarını doğrudan bir sütunda tutmak yerine her giriş ve çıkışı StokHareketi tablosuna kaydetmenin, geçmişe dönük raporlama ve hata ayıklama açısından daha güvenilir olduğunu öğrendim. Güncel stok bilgisinin bu hareketlerden hesaplanan bir görünüm (view) ile sunulmasına karar verdik.",
            "Tasarımı ekip lideriyle birlikte gözden geçirdik. Sipariş numarası için benzersiz indeks, silinen ürünlerin geçmiş siparişlerde görünmeye devam etmesi için \"pasif\" işareti kullanılması gibi önerileri tasarıma ekledim."),
        G("Entity Framework Core ile veri erişim katmanı",
            "Bugün dünkü tasarıma göre Entity Framework Core ile varlık sınıflarını oluşturdum. İlişkileri Fluent API ile tanımladım; sipariş silindiğinde sipariş satırlarının da silinmesi, ancak ürün silinmek istendiğinde geçmiş sipariş varsa işlemin engellenmesi için silme davranışlarını ayrı ayrı ayarladım.",
            "Ardından ilk migration'ı oluşturup test veritabanına uyguladım. Oluşan SQL betiğini inceleyerek sütun tiplerinin ve indekslerin beklediğim gibi oluştuğunu kontrol ettim. Para birimi alanlarında ondalık hassasiyetin açıkça belirtilmesi gerektiğini, aksi halde EF Core'un uyarı verdiğini öğrendim.",
            "Son olarak geliştirme ortamında kullanılmak üzere örnek kategori, ürün ve bayi verilerini ekleyen bir başlangıç verisi (seed) sınıfı yazdım. Böylece ekipteki herkes aynı örnek verilerle çalışabilecek."),
        G("Ürün ve stok API uç noktalarının geliştirilmesi",
            "Bugün ürün ve stok işlemleri için REST API uç noktalarını geliştirdim. Ürün listesini sayfalama ve kategoriye göre filtreleme ile döndüren GET uç noktasını, ürün ekleme ve güncelleme için POST ve PUT uç noktalarını yazdım. Veritabanı varlıklarını doğrudan dışarı açmak yerine istek ve yanıtlar için ayrı DTO sınıfları kullandım.",
            "Gelen verilerin doğrulanması için FluentValidation kütüphanesini kullandım; ürün adı boş bırakılamaz, fiyat sıfırdan büyük olmalı gibi kuralları tanımladım. Hatalı isteklerde API'nin 400 durum koduyla birlikte hangi alanın neden hatalı olduğunu belirten standart bir yanıt (ProblemDetails) döndürmesini sağladım.",
            "Uç noktaları Swagger arayüzü üzerinden test ettim. Olmayan bir ürün istendiğinde 404, başarılı eklemede 201 kodu ve yeni kaydın adresinin döndüğünü doğruladım."),
        G("Sipariş iş kuralları ve işlem (transaction) yönetimi",
            "Bugün projenin en kritik bölümü olan sipariş oluşturma servisini yazdım. Sipariş kaydedilirken her satır için depodaki stok miktarı kontrol ediliyor, stok yeterliyse StokHareketi tablosuna çıkış kaydı ekleniyor. Bu işlemlerin bir kısmı başarılı olup bir kısmı hata verirse veritabanında tutarsızlık oluşacağı için tüm adımları tek bir işlem (transaction) içinde topladım.",
            "Aynı ürünü aynı anda iki bayinin sipariş etmesi durumunda stokun eksiye düşebileceğini fark ettim. Ekip liderimin önerisiyle stok tablosuna satır sürümü (rowversion) alanı ekleyerek iyimser eşzamanlılık kontrolü uyguladım; çakışma olduğunda kullanıcıya \"stok bilgisi değişti, lütfen tekrar deneyiniz\" mesajı dönüyor.",
            "Gün sonunda iki ayrı tarayıcı sekmesinden aynı anda sipariş vererek çakışma senaryosunu denedim ve ikinci siparişin beklendiği gibi reddedildiğini gördüm."),
        G("JWT ile kimlik doğrulama ve rol tabanlı yetkilendirme",
            "Bugün API'ye kimlik doğrulama ekledim. Kullanıcı adı ve parola doğrulandığında JSON Web Token (JWT) üreten bir giriş uç noktası yazdım. Token içine kullanıcı kimliği, bayi numarası ve rol bilgisini ekledim; token'ın geçerlilik süresini 30 dakika olarak ayarlayıp yenileme (refresh) token mekanizmasını araştırdım.",
            "Yetkilendirme için \"Bayi\", \"DepoSorumlusu\" ve \"Yonetici\" rollerini tanımladım. Bir bayinin yalnızca kendi siparişlerini görebilmesi için sorgulara token'daki bayi numarasına göre filtre ekledim. Bu kontrolün yalnızca ön yüzde değil, mutlaka sunucu tarafında yapılması gerektiğini sorumlum özellikle vurguladı.",
            "Parolaların veritabanında düz metin olarak değil, ASP.NET Core Identity'nin parola özetleme (hash) yöntemiyle saklandığını inceledim. Swagger üzerinden token alıp yetkili ve yetkisiz istekleri deneyerek 401 ve 403 yanıtlarının doğru döndüğünü kontrol ettim."),
        G("Birim testlerinin yazılması",
            "Bugün sipariş servisi için xUnit ile birim testleri yazdım. Testlerde gerçek veritabanı yerine bellek içi veritabanı ve Moq kütüphanesiyle oluşturulan sahte (mock) bağımlılıklar kullandım. Her testi \"hazırla, çalıştır, doğrula\" (Arrange-Act-Assert) düzeninde yazmaya dikkat ettim.",
            "Stok yetersiz olduğunda siparişin reddedilmesi, indirimli fiyatın doğru hesaplanması, pasif ürünün sipariş edilememesi gibi toplam on iki test senaryosu hazırladım. Testlerden biri başarısız oldu; incelediğimde indirim oranının yüzde yerine ondalık olarak beklendiğini fark ettim ve servis kodundaki hatayı düzelttim.",
            "Kod kapsama (code coverage) raporunu çıkararak sipariş servisinin yaklaşık yüzde seksenini testlerle kapsadığımı gördüm. Testlerin her birleştirme isteğinde otomatik çalıştığını da öğrendim."),
        G("React ile ön yüz projesinin oluşturulması",
            "Bugün ön yüz tarafına geçtim. Vite ile yeni bir React projesi oluşturup TypeScript yapılandırmasını yaptım. Sayfalar arası geçiş için React Router'ı, API çağrıları için Axios'u projeye ekledim. Klasör yapısını sayfalar, bileşenler, servisler ve tipler olacak şekilde düzenledim.",
            "Tüm sayfalarda ortak kullanılacak üst menü, yan menü ve içerik alanından oluşan bir ana düzen (layout) bileşeni hazırladım. Giriş yapılmamışsa kullanıcıyı giriş sayfasına yönlendiren korumalı rota bileşenini yazdım. Token'ı her isteğe otomatik eklemek için Axios'a bir istek ara katmanı (interceptor) ekledim.",
            "Gün sonunda giriş sayfasını API'ye bağlayarak başarılı girişte ana sayfaya yönlendirmeyi, hatalı girişte uyarı mesajı göstermeyi tamamladım. API adresinin kod içine yazılmaması için ortam değişkenlerinden okunmasını sağladım; böylece aynı ön yüz kodu geliştirme ve test ortamlarında farklı sunuculara bağlanabiliyor."),
        G("Ürün listesi ekranı: sayfalama, arama ve filtreleme",
            "Bugün ürün listesi ekranını geliştirdim. Ürünleri tablo halinde gösteren bir bileşen yazdım ve API'deki sayfalama parametrelerini kullanarak sayfa geçişlerini ekledim. Kategori seçimi ve ürün adıyla arama için filtre alanları oluşturdum.",
            "Arama kutusuna her harf yazıldığında API'ye istek gitmesi gereksiz yük oluşturduğu için 400 milisaniyelik gecikme (debounce) uyguladım. Veri yüklenirken iskelet (skeleton) görünüm, sonuç bulunamadığında bilgilendirici bir boş durum mesajı gösterdim.",
            "Filtre değerlerini adres çubuğundaki sorgu parametrelerinde tuttum; böylece kullanıcı sayfayı yenilediğinde ya da bağlantıyı paylaştığında aynı filtrelerle listeye ulaşabiliyor. Ekranı farklı ekran genişliklerinde test ederek tablonun mobilde kart görünümüne geçmesini sağladım."),
        G("Sipariş oluşturma formu",
            "Bugün bayilerin sipariş oluşturacağı formu geliştirdim. Form yönetimi için React Hook Form, doğrulama için Zod kütüphanesini kullandım. Kullanıcı ürün seçip miktar girdikçe satır tutarları ve sipariş toplamı anlık olarak hesaplanıyor.",
            "Stok miktarını aşan bir değer girildiğinde alanın altında uyarı gösteriliyor ve gönder düğmesi pasif hale geliyor. Ancak son kontrolün yine sunucuda yapıldığını unutmadan, API'den dönen stok çakışması hatasını da kullanıcıya anlaşılır bir mesajla gösterdim.",
            "Formu klavye ile de kullanılabilir hale getirmek için alanların sekme sırasını ve etiketlerini düzenledim. Sipariş başarıyla oluşturulduğunda kullanıcıyı sipariş detay sayfasına yönlendirerek işlemi tamamladım."),
        G("Kod inceleme geri bildirimlerinin uygulanması",
            "Bugün ilk haftalarda yazdığım kodlar için açtığım birleştirme isteklerine gelen yorumlar üzerinde çalıştım. Ekip arkadaşlarım servis sınıflarımdan birinin çok fazla sorumluluk üstlendiğini belirtti; sipariş tutarı hesaplamasını ayrı bir sınıfa taşıyarak tek sorumluluk ilkesine uygun hale getirdim.",
            "Bir diğer yorum, API'de tarih alanlarının sunucunun saat dilimine göre döndüğü yönündeydi. Tarihleri UTC olarak saklayıp ön yüzde kullanıcının yerel saatine çevirecek şekilde düzenleme yaptım. Ayrıca sabit değer olarak yazdığım bazı metinleri yapılandırma dosyasına taşıdım.",
            "Kod incelemenin yalnızca hata bulmak için değil, ekip içinde bilgi paylaşımı için de önemli olduğunu gördüm. Ben de ekip arkadaşımın bir birleştirme isteğini inceleyerek okunabilirlikle ilgili iki öneride bulundum."),
        G("Sorgu performansının iyileştirilmesi",
            "Bugün test ortamındaki sipariş listesi sayfasının yavaş açıldığı bildirildi. SQL Server Profiler ile sayfa açılırken çalışan sorguları izlediğimde, her sipariş için bayi bilgisinin ayrı bir sorguyla çekildiğini (N+1 problemi) gördüm. Sorguyu Include ve projeksiyon (Select) kullanacak şekilde yeniden yazarak yüzlerce sorguyu tek sorguya indirdim.",
            "Ardından en sık kullanılan filtreler olan bayi ve sipariş tarihi alanları için birleşik indeks ekledim. Sorgunun yürütme planını karşılaştırdığımda tablo taraması (table scan) yerine indeks araması (index seek) yapıldığını gördüm. Salt okunur sorgularda AsNoTracking kullanmanın bellek kullanımını azalttığını da öğrendim.",
            "Yaptığım değişikliklerden sonra sayfa yanıt süresi yaklaşık 3,2 saniyeden 250 milisaniyeye düştü. Ölçüm sonuçlarını iş kaydına ekleyerek değişikliği ekibe sundum."),
        G("Raporlama ve Excel'e aktarma",
            "Bugün yöneticilerin kullanacağı aylık satış ve stok raporu ekranı üzerinde çalıştım. API tarafında tarih aralığı, bayi ve kategoriye göre gruplanmış toplamları döndüren bir uç nokta yazdım. Büyük veri setlerinde hesaplamayı uygulama yerine veritabanında yapmak için sorguyu gruplama ile yazdım.",
            "Raporun Excel dosyası olarak indirilebilmesi için ClosedXML kütüphanesini kullandım. Başlık satırını kalın ve sabit yaptım, para birimi sütunlarına sayı biçimi uyguladım. Ön yüzde ise aylık satış toplamlarını Recharts kütüphanesiyle sütun grafiği olarak gösterdim.",
            "Raporu test ederken sıfır satış olan ayların grafikte hiç görünmediğini fark ettim. Eksik ayları sıfır değeriyle tamamlayan bir düzeltme yaparak grafiğin her zaman on iki ayı göstermesini sağladım."),
        G("Loglama ve hata yönetimi",
            "Bugün uygulamaya merkezi loglama ve hata yönetimi ekledim. Serilog kütüphanesini yapılandırarak logların hem dosyaya hem de şirketin kullandığı log sunucusuna yazılmasını sağladım. Her isteğe benzersiz bir izleme numarası (correlation id) ekleyerek bir hatanın tüm adımlarının loglarda takip edilebilmesini sağladım.",
            "Yakalanmayan hataların kullanıcıya teknik ayrıntı göstermemesi için genel bir hata yakalama ara katmanı (middleware) yazdım. Kullanıcıya yalnızca anlaşılır bir mesaj ve izleme numarası gösteriliyor; ayrıntılı hata ise loglara yazılıyor. Loglara parola, token gibi hassas bilgilerin yazılmaması için filtre ekledim.",
            "Log seviyelerinin (Information, Warning, Error) doğru kullanılmasının, canlı ortamda sorun ararken ne kadar zaman kazandırdığını sorumlumdan dinlediğim örneklerle daha iyi anladım."),
        G("Docker ile uygulamanın konteynerleştirilmesi",
            "Bugün API ve ön yüz projeleri için Dockerfile dosyaları hazırladım. API için çok aşamalı derleme (multi-stage build) kullanarak derleme araçlarının son imaja girmemesini sağladım ve imaj boyutunu önemli ölçüde küçülttüm. Ön yüz için derlenen statik dosyaları Nginx ile sunan bir imaj oluşturdum.",
            "Ardından API, ön yüz ve SQL Server'ı birlikte ayağa kaldıran bir docker-compose dosyası yazdım. Bağlantı bilgilerini ortam değişkenleriyle verdim ve veritabanı verilerinin konteyner silindiğinde kaybolmaması için kalıcı birim (volume) tanımladım.",
            "Yeni katılan bir geliştiricinin tek komutla tüm sistemi çalıştırabildiğini görmek için projeyi temiz bir sanal makinede denedim. Eksik bir ortam değişkeni nedeniyle aldığım hatayı README dosyasına not olarak ekledim."),
        G("Entegrasyon testleri ve kullanıcı kabul testi",
            "Bugün API için entegrasyon testleri yazdım. WebApplicationFactory kullanarak uygulamayı test içinde ayağa kaldırdım ve testlerin gerçek HTTP istekleriyle çalışmasını sağladım. Giriş yapıp sipariş oluşturma, siparişi listeleme ve başka bir bayinin siparişine erişememe gibi uçtan uca senaryoları test ettim.",
            "Öğleden sonra test ekibiyle birlikte iki bayi temsilcisinin katıldığı kullanıcı kabul testine katıldım. Kullanıcılar sipariş formunda ürün kodu ile hızlı arama yapabilmek istediklerini belirtti; bu öneriyi iş kaydı olarak açtık. Testte bulunan bir hata, ürün adında Türkçe karakter olduğunda aramanın sonuç vermemesiydi.",
            "Hatanın veritabanı sıralama (collation) ayarından kaynaklandığını bulup arama sorgusunu Türkçe karakterlere duyarlı olacak şekilde düzelttim ve testi tekrarladım."),
        G("Teknik dokümantasyon hazırlanması",
            "Bugün geliştirdiğim modüllerin dokümantasyonunu hazırladım. API uç noktalarına XML açıklamaları ekleyerek Swagger sayfasında her uç noktanın amacının, parametrelerinin ve olası yanıtlarının görünmesini sağladım. Örnek istek ve yanıtları da dokümana ekledim.",
            "Proje deposundaki README dosyasını kurulum, yapılandırma, veritabanı migration'larının uygulanması ve testlerin çalıştırılması başlıklarıyla güncelledim. Ayrıca bayi kullanıcıları için ekran görüntüleriyle desteklenmiş kısa bir sipariş oluşturma kılavuzu yazdım.",
            "Dokümantasyonun kod kadar önemli olduğunu, iyi yazılmış bir kurulum belgesinin yeni gelen birinin projeye uyum süresini günlerden saatlere indirebileceğini bu çalışma sırasında daha iyi anladım."),
        G("Staj çalışmalarının sunumu ve değerlendirme",
            "Stajımın son gününde staj süresince yaptığım çalışmaları yazılım ekibine sundum. Sunumda veritabanı tasarımından başlayarak API, kimlik doğrulama, ön yüz ekranları, performans iyileştirmesi ve Docker yapılandırması gibi aşamaları canlı demo ile gösterdim.",
            "Sorumlum, sipariş servisinde uyguladığım eşzamanlılık kontrolünün ve performans iyileştirmesinin projede doğrudan kullanılacağını belirtti. Ekip arkadaşlarımdan test yazma alışkanlığımı geliştirmem ve büyük birleştirme istekleri yerine daha küçük parçalar halinde çalışmam yönünde geri bildirim aldım.",
            "Bu staj sayesinde derslerde teorik olarak öğrendiğim veritabanı, yazılım mühendisliği ve web programlama konularını gerçek bir projede uygulama fırsatı buldum. Ekip içinde çalışma, kod inceleme ve sürüm kontrolü gibi mesleki alışkanlıklar kazandım."),
    ];
}
