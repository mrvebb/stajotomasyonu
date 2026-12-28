using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

public static class EvrakKodlari
{
    public const string Form1 = "FORM1";
    public const string Form2 = "FORM2";
    public const string Spas = "SPAS";
    public const string Form6 = "FORM6";
    public const string Transkript = "TRANSKRIPT";
    public const string Sgk = "SGK";
    public const string Form3 = "FORM3";
    public const string Form4 = "FORM4";
    public const string Rapor = "RAPOR";
    public const string Form7 = "FORM7";
    public const string Dekont = "DEKONT";
    public const string Izin = "IZIN";

    // Islak imzalı asıl nüshası komisyona elden teslim edilen evraklar (Form 2'nin 2 nüshası, kapalı zarfta Form 3 / Form 4,
    // imzalı-kaşeli staj raporu). Diğerleri (Form 1, e-Devlet'ten alınan SPAS ve SGK belgesi vb.) için sistemdeki dosya yeterlidir.
    public static readonly string[] AsilNushaGerekenler = [Form2, Form3, Form4, Rapor];
    public static bool AsilNushaGerekir(string kod) => AsilNushaGerekenler.Contains(kod);

    // Aynı türden birden fazla yüklenebilen evraklar (her ödeme / her izin için ayrı belge); yenisi eskisinin yerine geçmez
    public static readonly string[] Coklu = [Dekont, Izin];

    // Öğrencinin göremeyeceği, iş yerinin kapalı zarfla gönderdiği belgeler (Yönerge Madde 12)
    public static readonly string[] Gizli = [Form3, Form4];
}

public static class Durumlar
{
    // Bitmiş/geçersiz sayılan başvurular; aynı aşama için yeniden başvuru yapılabilir
    public static readonly BasvuruDurumu[] Pasif = [BasvuruDurumu.Reddedildi, BasvuruDurumu.IptalEdildi, BasvuruDurumu.Basarisiz];

    public static readonly BasvuruDurumu[] Sonuclanmis =
        [BasvuruDurumu.Basarili, BasvuruDurumu.Basarisiz];

    // Öğrencinin form ve evrakları düzenleyip komisyona gönderebildiği durumlar
    public static readonly BasvuruDurumu[] Duzenlenebilir = [BasvuruDurumu.Taslak, BasvuruDurumu.EvrakEksik];

    // Komisyona gönderilmiş (veya onaylanıp KPTO'ya gönderilmiş) başvuru, staj başlayana kadar düzenlenebilir.
    // Her düzenleme kaydedilir ve komisyona (onaylıysa KPTO'ya da) gösterilir.
    public static readonly BasvuruDurumu[] GonderimSonrasiDuzenlenebilir = [BasvuruDurumu.Gonderildi, BasvuruDurumu.KomisyonOnayladi];

    // Öğrencinin staj ücreti alıp almadığını beyan edebildiği durumlar (onaydan rapor teslimine kadar)
    public static readonly BasvuruDurumu[] UcretBeyanEdilebilir =
        [BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor, BasvuruDurumu.DuzeltmeIstendi];

    // Staj ücreti dekontunun yüklenebildiği durumlar (ödeme staj sırasında veya bitiminde yapılır)
    public static readonly BasvuruDurumu[] DekontYuklenebilir =
    [
        BasvuruDurumu.DevamEdiyor, BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede,
        BasvuruDurumu.DuzeltmeIstendi, BasvuruDurumu.Basarili, BasvuruDurumu.Basarisiz
    ];

    // Staj defterinin tutulduğu ve sonrası
    public static readonly BasvuruDurumu[] DefterliDurumlar =
    [
        BasvuruDurumu.DevamEdiyor, BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede,
        BasvuruDurumu.DuzeltmeIstendi, BasvuruDurumu.Basarili, BasvuruDurumu.Basarisiz
    ];

    // Komisyonun final değerlendirmesini bekleyenler
    public static readonly BasvuruDurumu[] Degerlendirme =
        [BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede, BasvuruDurumu.DuzeltmeIstendi];

    // İş yeri sorumlusunun takip ettiği durumlar
    public static readonly BasvuruDurumu[] SorumluTakip =
    [
        BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor, BasvuruDurumu.RaporTeslimEdildi,
        BasvuruDurumu.Degerlendirmede, BasvuruDurumu.DuzeltmeIstendi
    ];

    // Öğrencinin iptal edebileceği durumlar
    public static readonly BasvuruDurumu[] IptalEdilebilir =
        [BasvuruDurumu.Gonderildi, BasvuruDurumu.EvrakEksik, BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor];
}

// Yönerge ve bölüm esaslarındaki başvuru kurallarının tek yerden kontrolü
public class BasvuruKurallari(StajDbContext db)
{
    // Devam zorunluluğu olan dersi kalmamış bu sınıftaki öğrenciler stajı istediği zaman yapabilir
    public const int SerbestStajSinifi = 4;

    public static bool SerbestStajHakki(Ogrenci o) => o.Sinif >= SerbestStajSinifi;

    // Öğrenci 4. sınıfsa ve alttan devam zorunlu dersi olmadığını beyan ettiyse dönem açılmasını beklemez: staj tarihleri
    // dönem aralığına ve son başvuru / evrak tarihlerine bağlı değildir (Yönerge 7-h'deki 4 hafta kuralı geçerlidir).
    // Beyan transkriptle belgelenir (bkz. GonderimEvraklari).
    public static bool SerbestStaj(Ogrenci o, StajBasvurusu b) => SerbestStajHakki(o) && b.DevamZorunluDersYok;

    // Yaz dönemi aralığındaki staj yaz stajıdır; serbest stajda aralık dışındaki tarihler ders dönemi stajı sayılır
    public static StajDonemiTipi DonemTipiBelirle(StajBasvurusu b, AkademikDonem donem, bool serbest) =>
        donem.DonemTipi != DonemTipi.Yaz ? StajDonemiTipi.DersDonemi
        : serbest && (b.BaslangicTarihi < donem.BaslangicTarihi || b.BitisTarihi > donem.BitisTarihi) ? StajDonemiTipi.DersDonemi
        : StajDonemiTipi.YazTatili;

    // Bir tarihin düştüğü akademik yıl ve dönem: Eylül-Ocak Güz, Şubat-Mayıs Bahar, Haziran-Ağustos Yaz
    public static (string AkademikYil, DonemTipi Tip) TakvimDonemi(DateOnly t)
    {
        var yil = t.Month >= 9 ? t.Year : t.Year - 1;
        return ($"{yil}-{yil + 1}", t.Month is >= 9 or 1 ? DonemTipi.Guz : t.Month <= 5 ? DonemTipi.Bahar : DonemTipi.Yaz);
    }

    // Serbest stajda öğrenci dönem seçmez; staj, kayıt ve raporlar için başlangıç tarihinin dönemine yazılır.
    // Komisyon o dönemi henüz açmadıysa başvuruya KAPALI bir dönem kaydı oluşturulur (kaydetmek çağırana aittir).
    public async Task<AkademikDonem> SerbestDonemAsync(DateOnly baslangic)
    {
        var kapsayan = await db.AkademikDonemler.Where(d => d.BaslangicTarihi <= baslangic && d.BitisTarihi >= baslangic)
            .OrderByDescending(d => d.AktifMi).ThenByDescending(d => d.BaslangicTarihi).FirstOrDefaultAsync();
        if (kapsayan is not null) return kapsayan;

        var (yil, tip) = TakvimDonemi(baslangic);
        if (await db.AkademikDonemler.FirstOrDefaultAsync(d => d.AkademikYil == yil && d.DonemTipi == tip) is { } mevcut) return mevcut;

        var ilkYil = int.Parse(yil[..4]);
        var (bas, bitis) = tip switch
        {
            DonemTipi.Guz => (new DateOnly(ilkYil, 9, 1), new DateOnly(ilkYil + 1, 1, 31)),
            DonemTipi.Bahar => (new DateOnly(ilkYil + 1, 2, 1), new DateOnly(ilkYil + 1, 5, 31)),
            _ => (new DateOnly(ilkYil + 1, 6, 1), new DateOnly(ilkYil + 1, 8, 31))
        };
        var donem = new AkademikDonem
        {
            AkademikYil = yil, DonemTipi = tip, BaslangicTarihi = bas, BitisTarihi = bitis,
            BasvuruSonTarihi = bas, EvrakSonTarihi = bas, RaporSonTarihi = bitis.AddDays(30), AktifMi = false
        };
        db.AkademikDonemler.Add(donem);
        return donem;
    }

    // Aynı aşamaya (Staj 1 / Staj 2) aynı anda tek başvuru yapılabilir. aktifler: öğrencinin Durumlar.Pasif dışındaki başvuruları.
    // Öğrencinin şu an başvurabileceği hiçbir aşama yoksa engel oluşturan başvuruyu döndürür.
    public static StajBasvurusu? YeniBasvuruyuEngelleyen(IReadOnlyCollection<StajBasvurusu> aktifler)
    {
        var staj1 = aktifler.FirstOrDefault(b => b.StajAsamasi == StajAsamasi.Staj1);
        if (staj1 is null) return null;
        // Staj 1 henüz onaylanmadıysa ne yeni Staj 1'e ne Staj 2'ye başvurulabilir
        if (staj1.Durum is BasvuruDurumu.Taslak or BasvuruDurumu.Gonderildi or BasvuruDurumu.EvrakEksik) return staj1;
        return aktifler.FirstOrDefault(b => b.StajAsamasi == StajAsamasi.Staj2);
    }

    public static string AyniAsamaMesaji(StajBasvurusu mevcut) =>
        $"{mevcut.StajAsamasi.GorunenAd()} için zaten bir başvurunuz var (durum: {mevcut.Durum.GorunenAd()}). Aynı staja aynı anda birden fazla başvuru yapılamaz; "
        + mevcut.Durum switch
        {
            BasvuruDurumu.Basarili => "bu stajı başarıyla tamamladınız.",
            BasvuruDurumu.Taslak => "önce taslağınızı tamamlayınız veya siliniz.",
            _ => "yeni başvuru ancak mevcut başvurunuz komisyonca reddedilirse (veya staj iptal edilir ya da başarısız sayılırsa) yapılabilir."
        };

    // Komisyona göndermek için yüklenmesi gereken evraklar
    public static string[] GonderimEvraklari(StajBasvurusu b) =>
        b.StajDonemiTipi == StajDonemiTipi.DersDonemi || b.DevamZorunluDersYok
            ? [EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript]
            : [EvrakKodlari.Form2, EvrakKodlari.Spas];

    // Bugün gönderilen bir başvuru için staja en erken başlanabilecek tarih
    // (Yönerge 7-h, dönem aralığı ve staj son başvuru tarihinden sonra başlamalı)
    public static DateOnly EnErkenBaslangic(AkademikDonem donem, StajAyarlari ayar, DateOnly bugun)
    {
        DateOnly[] sinirlar = [bugun.AddDays(7 * ayar.MinBasvuruOnceHafta), donem.BaslangicTarihi, donem.BasvuruSonTarihi.AddDays(1)];
        return sinirlar.Max();
    }

    // Dönemin tutarlılığı: son başvuru tarihinde başvuran bir öğrencinin bile en az bir stajı (gereken iş günü)
    // staj aralığının içinde tamamlayabilmesi gerekir; aksi halde döneme kimse başvuramaz. Sığıyorsa null döner.
    public static string? DonemSigmazsaHata(AkademikDonem donem, StajAyarlari ayar, ISet<DateOnly> tatiller)
    {
        var gereken = Math.Max(ayar.Staj1Gun, ayar.Staj2Gun);
        var enErken = EnErkenBaslangic(donem, ayar, donem.BasvuruSonTarihi);
        var enErkenBitis = IsGunuHesaplayici.BitisTarihiHesapla(enErken, gereken, false, tatiller);
        if (enErkenBitis <= donem.BitisTarihi) return null;
        var kalan = enErken > donem.BitisTarihi ? 0 : IsGunuHesaplayici.IsGunuSay(enErken, donem.BitisTarihi, false, tatiller);
        return $"Son başvuru tarihinde ({donem.BasvuruSonTarihi:dd.MM.yyyy}) başvuran öğrenci staja en erken {enErken:dd.MM.yyyy} tarihinde başlayabilir. "
             + $"Bu tarihten staj bitişine ({donem.BitisTarihi:dd.MM.yyyy}) kadar {kalan} iş günü var; bir staj için en az {gereken} iş günü gerekir "
             + $"(en erken {enErkenBitis:dd.MM.yyyy} tarihinde biter). Staj bitiş tarihini ileri alınız veya son başvuru tarihini öne çekiniz.";
    }

    // b.Evraklar ve EvrakTipi yüklü olmalıdır
    public static List<string> EksikEvraklar(StajBasvurusu b, IEnumerable<string> gerekenKodlar, IEnumerable<EvrakTipi> tipler) =>
        gerekenKodlar
            .Where(kod => !b.Evraklar.Any(e => e.EvrakTipi.Kod == kod && e.Durum != EvrakDurumu.Reddedildi))
            .Select(kod => tipler.First(t => t.Kod == kod).Ad)
            .ToList();

    // Staj raporunun teslim edilebilmesi için tamamlanması gerekenler.
    // b.DefterGunleri, b.Evraklar(+EvrakTipi) ve b.Kararlar yüklü olmalıdır.
    public static List<string> RaporTeslimEksikleri(StajBasvurusu b, ISet<DateOnly> tatiller, DateOnly bugun)
    {
        var eksikler = new List<string>();
        var raporlar = b.Evraklar.Where(e => e.EvrakTipi.Kod == EvrakKodlari.Rapor).ToList();

        if (b.Durum == BasvuruDurumu.DuzeltmeIstendi)
        {
            var sonDuzeltme = b.Kararlar.Where(k => k.Sonuc == KararSonucu.DuzeltmeIstendi).Max(k => (DateTime?)k.KararTarihi);
            if (!raporlar.Any(r => sonDuzeltme is null || r.YuklenmeTarihi > sonDuzeltme))
                eksikler.Add("Komisyonun istediği düzeltmeleri yaptıktan sonra raporun yeni halini yükleyiniz.");
            return eksikler;
        }

        if (bugun < b.BitisTarihi)
            eksikler.Add($"Staj {b.BitisTarihi:dd.MM.yyyy} tarihinde bitecek; rapor staj bittikten sonra teslim edilir.");

        var isGunleri = IsGunuHesaplayici.IsGunleri(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller).ToList();
        var bosGun = isGunleri.Count(t => b.DefterGunleri.All(g => g.Tarih != t));
        if (bosGun > 0)
            eksikler.Add($"Staj defterinde doldurulmamış {bosGun} gün var (her iş günü için en az bir sayfa yazılmalıdır).");

        var sayfasiz = b.DefterGunleri.Count(g => g.DevamDurumu == DevamDurumu.Geldi && g.SayfaDosyaYolu is null);
        if (sayfasiz > 0)
            eksikler.Add($"Rapor sayfası (PDF) yüklenmemiş {sayfasiz} gün var.");

        var onaysiz = b.DefterGunleri.Count(g => g.SorumluOnayi != GunOnayDurumu.Onaylandi);
        if (onaysiz > 0)
            eksikler.Add($"İş yeri sorumlusunun onaylamadığı {onaysiz} defter günü var.");

        if (raporlar.Count == 0)
            eksikler.Add("Her sayfası imzalı ve kaşeli staj raporunun taranmış halini (PDF) yükleyiniz.");

        // Staj ücreti: öğrenci ücret alıp almadığını belirtmeli; alıyorsa en az bir dekont yüklemiş olmalı
        if (b.UcretAliyorMu is null)
            eksikler.Add("Staj ücreti alıp almadığınızı \"Staj Ücreti\" bölümünden belirtiniz.");
        else if (b.UcretAliyorMu == true && !b.Evraklar.Any(e => e.EvrakTipi.Kod == EvrakKodlari.Dekont && e.Durum != EvrakDurumu.Reddedildi))
            eksikler.Add("Staj ücreti aldığınızı belirttiniz; ödemenin banka dekontunu \"Staj Ücreti Dekontu\" olarak yükleyiniz.");

        return eksikler;
    }

    public async Task<List<string>> KontrolEtAsync(StajBasvurusu b, Ogrenci ogrenci, Firma firma, AkademikDonem donem,
        StajAyarlari ayar, bool gonderim)
    {
        var hatalar = new List<string>();
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var serbest = SerbestStaj(ogrenci, b);

        // Yönerge 5-c
        if (ogrenci.TamamlananYariyil < ayar.MinYariyil)
            hatalar.Add($"Staja başlayabilmek için en az {ayar.MinYariyil} yarıyıl tamamlamış olmanız gerekir (Yönerge Madde 5-c).");

        if (b.BitisTarihi < b.BaslangicTarihi)
            hatalar.Add("Bitiş tarihi başlangıç tarihinden önce olamaz.");

        // Ders döneminde (Güz/Bahar) staj, devam zorunluluğu olan dersi kalmamış 4. sınıf öğrencileri içindir
        if (!serbest && donem.DonemTipi != DonemTipi.Yaz)
            hatalar.Add(SerbestStajHakki(ogrenci)
                ? "Ders döneminde staj yapabilmek için devam zorunluluğu olan dersinizin kalmadığını beyan etmeniz gerekir."
                : $"Ders döneminde staj yalnızca devam zorunluluğu olan dersi kalmamış {SerbestStajSinifi}. sınıf öğrencileri içindir; yaz dönemini seçiniz.");

        // Rehber 6-a: yaz stajı dekanlığın belirlediği aralıkta yapılır. Serbest stajda tarihler dönem aralığına bağlı değildir.
        if (!serbest && (b.BaslangicTarihi < donem.BaslangicTarihi || b.BitisTarihi > donem.BitisTarihi))
            hatalar.Add($"Staj tarihleri seçilen dönemin staj aralığında ({donem.BaslangicTarihi:dd.MM.yyyy} – {donem.BitisTarihi:dd.MM.yyyy}) olmalıdır."
                        + (SerbestStajHakki(ogrenci) ? " Alttan devam zorunluluğu olan dersiniz yoksa bunu transkriptinizle beyan ederek istediğiniz tarihlerde staj yapabilirsiniz." : ""));

        // Bölüm Esasları 2-c: Staj 1 ve Staj 2 için 20'şer iş günü
        var gereken = ayar.GerekenGun(b.StajAsamasi);
        if (b.ToplamIsGunu < gereken)
            hatalar.Add($"{b.StajAsamasi.GorunenAd()} en az {gereken} iş günü olmalıdır. Seçtiğiniz tarihler {b.ToplamIsGunu} iş günü ediyor (Pazar ve resmi tatiller sayılmaz).");
        // Bir staj en fazla StajMaxGun (varsayılan 30) iş günü olabilir
        else if (b.ToplamIsGunu > ayar.StajMaxGun)
            hatalar.Add($"{b.StajAsamasi.GorunenAd()} en fazla {ayar.StajMaxGun} iş günü olabilir. Seçtiğiniz tarihler {b.ToplamIsGunu} iş günü ediyor; bitiş tarihini öne alınız.");

        if (firma.OnayDurumu == FirmaOnayDurumu.UygunDegil)
            hatalar.Add($"\"{firma.FirmaAdi}\" staj komisyonu tarafından staj yeri olarak uygun bulunmamıştır.");

        if (gonderim)
        {
            // Yönerge 7-h: başvuru staj başlangıcından en az 4 hafta önce yapılır
            var enErken = bugun.AddDays(7 * ayar.MinBasvuruOnceHafta);
            if (b.BaslangicTarihi < enErken)
                hatalar.Add($"Başvuru, staj başlangıcından en az {ayar.MinBasvuruOnceHafta} hafta önce yapılmalıdır (Yönerge Madde 7-h). Bugün gönderilen bir başvuru için en erken başlangıç tarihi {enErken:dd.MM.yyyy}.");

            // Dönemin son başvuru / evrak tarihleri serbest stajda uygulanmaz
            if (!serbest)
            {
                // Staj, dönemin son başvuru tarihinden sonra başlamalıdır
                if (b.BaslangicTarihi <= donem.BasvuruSonTarihi)
                    hatalar.Add($"Staj başlangıç tarihi, dönemin son başvuru tarihinden ({donem.BasvuruSonTarihi:dd.MM.yyyy}) sonra olmalıdır.");

                // Komisyonun evrakı eksik bulduğu başvuru, son evrak gönderme tarihine kadar tamamlanabilir
                if (b.Durum == BasvuruDurumu.EvrakEksik)
                {
                    if (bugun > donem.EvrakSonTarihi)
                        hatalar.Add($"Bu dönem için son evrak gönderme tarihi ({donem.EvrakSonTarihi:dd.MM.yyyy}) geçmiştir.");
                }
                else if (bugun > donem.BasvuruSonTarihi)
                    hatalar.Add($"Bu dönem için başvuru son tarihi ({donem.BasvuruSonTarihi:dd.MM.yyyy}) geçmiştir.");
            }
        }

        var digerleri = await db.StajBasvurulari
            .Include(x => x.Firma)
            .Where(x => x.OgrenciID == ogrenci.OgrenciID && x.BasvuruID != b.BasvuruID && !Durumlar.Pasif.Contains(x.Durum))
            .AsNoTracking()
            .ToListAsync();

        if (digerleri.FirstOrDefault(x => x.StajAsamasi == b.StajAsamasi) is { } ayniAsama)
            hatalar.Add(AyniAsamaMesaji(ayniAsama));

        // Staj 2: Staj 1 komisyonca onaylanmış olmalı ve Staj 2, Staj 1 bittikten sonra başlamalıdır.
        // Böylece iki staj aynı yaz arka arkaya (ör. 3. sınıf sonunda) ya da ayrı yazlarda yapılabilir.
        if (b.StajAsamasi == StajAsamasi.Staj2)
        {
            if (ogrenci.TamamlananYariyil < ayar.Staj2MinYariyil)
                hatalar.Add($"Staj 2 için en az {ayar.Staj2MinYariyil} yarıyıl tamamlamış olmanız gerekir (Staj 2 en erken 3. sınıfın sonunda yapılır).");

            var staj1 = digerleri.Where(x => x.StajAsamasi == StajAsamasi.Staj1).OrderByDescending(x => x.OlusturmaTarihi).FirstOrDefault();
            if (staj1 is null)
                // Reddedilen, iptal edilen veya başarısız Staj 1 "yapılmamış" sayılır (Durumlar.Pasif)
                hatalar.Add("Staj 2 başvurusu için önce Staj 1'inizin komisyonca onaylanmış olması gerekir. Staj 1 yapılmamış, reddedilmiş veya başarısız sayılmışsa önce Staj 1'i yapınız.");
            else if (staj1.Durum is BasvuruDurumu.Taslak or BasvuruDurumu.Gonderildi or BasvuruDurumu.EvrakEksik)
                hatalar.Add($"Staj 1 başvurunuz henüz komisyonca onaylanmadı (şu anki durum: {staj1.Durum.GorunenAd()}). Staj 1 onaylandıktan sonra Staj 2'ye başvurabilirsiniz; iki staj arka arkaya yapılabilir.");
            else if (b.BaslangicTarihi <= staj1.BitisTarihi)
                hatalar.Add($"Staj 2, Staj 1 bittikten sonra başlamalıdır. Staj 1'iniz {staj1.BitisTarihi:dd.MM.yyyy} tarihinde bitiyor; Staj 2 en erken ertesi iş günü başlayabilir.");
        }

        // Rehber 1: aynı iş yerinde yapılırsa farklı alanda/departmanda olmalıdır
        if (digerleri.Any(x => x.FirmaID == b.FirmaID && Dogrulama.Normalize(x.Departman) == Dogrulama.Normalize(b.Departman)))
            hatalar.Add("Staj 1 ve Staj 2 aynı iş yerinde yapılabilir ancak farklı departmanlarda olmalıdır (Staj Rehberi Madde 1).");

        // Yönerge 7-d: stajlardan yalnızca biri üniversite kurumlarında yapılabilir
        if (firma.KurumTuru == KurumTuru.Universite && digerleri.Any(x => x.Firma.KurumTuru == KurumTuru.Universite))
            hatalar.Add("Stajlardan yalnızca biri üniversite veya üniversiteye bağlı kurumlarda yapılabilir (Yönerge Madde 7-d).");

        if (digerleri.Any(x => x.BaslangicTarihi <= b.BitisTarihi && b.BaslangicTarihi <= x.BitisTarihi))
            hatalar.Add("Staj tarihleriniz diğer stajınızın tarihleriyle çakışıyor.");

        return hatalar;
    }
}
