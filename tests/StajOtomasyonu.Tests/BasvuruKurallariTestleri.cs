using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// Yönerge ve bölüm uygulama esaslarındaki başvuru kuralları. Okul yönergeyi değiştirdiğinde
// (ör. Sistem Ayarları'ndan gün/hafta sayısı) hangi kuralın etkilendiği bu testlerden görülür.
public class BasvuruKurallariTestleri : IDisposable
{
    private static readonly DateOnly Bugun = DateOnly.FromDateTime(DateTime.Today);
    private static readonly HashSet<DateOnly> TatilYok = [];

    private static StajAyarlari Ayar(int minBasvuruOnceHafta = 4, int minYariyil = 4, int stajMaxGun = 30) =>
        new(Staj1Gun: 20, Staj2Gun: 20, MinYariyil: minYariyil, MinBasvuruOnceHafta: minBasvuruOnceHafta, DersDonemiMinHaftalikGun: 3,
            IptalSuresiGun: 7, ItirazSuresiGun: 7, DefterMinKarakter: 50, MaxDosyaMB: 10, Uzantilar: [".pdf"], StajMaxGun: stajMaxGun);

    private readonly StajDbContext db;
    private readonly Ogrenci ogrenci;
    private readonly Firma firmaA;
    private readonly Firma firmaB;
    private readonly AkademikDonem donem;

    public BasvuruKurallariTestleri()
    {
        db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        ogrenci = new Ogrenci
        {
            OgrenciNo = "233301047", TCKN = Dogrulama.TcknTamamla("100000007"), Sinif = 3, TamamlananYariyil = 6,
            Kullanici = new Kullanici { Email = "233301047@ogr.selcuk.edu.tr", SifreHash = "-", Rol = Rol.Ogrenci, Ad = "Test", Soyad = "Öğrenci" }
        };
        firmaA = new Firma { FirmaAdi = "A Yazılım", Adres = "-", Sehir = "Konya", OnayDurumu = FirmaOnayDurumu.Uygun };
        firmaB = new Firma { FirmaAdi = "B Ağ", Adres = "-", Sehir = "Ankara", OnayDurumu = FirmaOnayDurumu.Uygun };
        donem = new AkademikDonem
        {
            AkademikYil = "2026-2027", DonemTipi = DonemTipi.Yaz, AktifMi = true,
            BaslangicTarihi = Bugun.AddDays(-400), BitisTarihi = Bugun.AddDays(400), BasvuruSonTarihi = Bugun.AddDays(7), EvrakSonTarihi = Bugun.AddDays(14), RaporSonTarihi = Bugun.AddDays(420)
        };
        db.AddRange(ogrenci, firmaA, firmaB, donem);
        db.SaveChanges();
    }

    public void Dispose() => db.Dispose();

    private StajBasvurusu Basvuru(StajAsamasi asama, DateOnly baslangic, Firma? firma = null, string departman = "Yazılım Geliştirme",
        BasvuruDurumu durum = BasvuruDurumu.Taslak, int gun = 20)
    {
        var bitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, gun, false, TatilYok);
        firma ??= firmaA;
        return new StajBasvurusu
        {
            OgrenciID = ogrenci.OgrenciID, FirmaID = firma.FirmaID, Firma = firma, DonemID = donem.DonemID, StajAsamasi = asama,
            Departman = departman, BaslangicTarihi = baslangic, BitisTarihi = bitis,
            ToplamIsGunu = IsGunuHesaplayici.IsGunuSay(baslangic, bitis, false, TatilYok), Durum = durum
        };
    }

    // Öğrencinin daha önce yaptığı bir stajı veritabanına ekler
    private StajBasvurusu GecmisStaj(StajAsamasi asama, BasvuruDurumu durum, Firma? firma = null, string departman = "Yazılım Geliştirme", DateOnly? baslangic = null)
    {
        var b = Basvuru(asama, baslangic ?? Bugun.AddDays(-200), firma ?? firmaB, departman, durum);
        db.StajBasvurulari.Add(b);
        db.SaveChanges();
        return b;
    }

    private Task<List<string>> Kontrol(StajBasvurusu b, StajAyarlari? ayar = null, bool gonderim = true) =>
        new BasvuruKurallari(db).KontrolEtAsync(b, ogrenci, b.Firma, donem, ayar ?? Ayar(), gonderim);

    // ---------------- Staj 1 → Staj 2 kuralı ----------------

    [Fact]
    public async Task Staj1_yokken_Staj2_basvurusu_reddedilir()
    {
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60)));
        Assert.Contains(hatalar, h => h.Contains("önce Staj 1'inizin komisyonca onaylanmış"));
    }

    [Fact]
    public async Task Staj1_basariliysa_Staj2_basvurusu_kabul_edilir()
    {
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarili);
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60)));
        Assert.Empty(hatalar);
    }

    [Theory]
    [InlineData(BasvuruDurumu.Gonderildi, "henüz komisyonca onaylanmadı")]
    [InlineData(BasvuruDurumu.EvrakEksik, "henüz komisyonca onaylanmadı")]
    public async Task Staj1_onaylanmadan_Staj2_basvurusu_reddedilir(BasvuruDurumu staj1Durumu, string beklenen)
    {
        GecmisStaj(StajAsamasi.Staj1, staj1Durumu);
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60)));
        Assert.Contains(hatalar, h => h.Contains(beklenen));
    }

    // 3. sınıfın yazında Staj 1 ve Staj 2 arka arkaya yapılabilir: Staj 1 onaylı/devam ederken Staj 2'ye başvurulur
    [Theory]
    [InlineData(BasvuruDurumu.KomisyonOnayladi)]
    [InlineData(BasvuruDurumu.DevamEdiyor)]
    [InlineData(BasvuruDurumu.Degerlendirmede)]
    public async Task Staj1_bitince_baslayan_Staj2_arka_arkaya_kabul_edilir(BasvuruDurumu staj1Durumu)
    {
        var staj1 = GecmisStaj(StajAsamasi.Staj1, staj1Durumu, firmaA, "Yazılım Geliştirme", baslangic: Bugun.AddDays(35));
        var ertesiGun = staj1.BitisTarihi.AddDays(staj1.BitisTarihi.DayOfWeek == DayOfWeek.Friday ? 3 : 1);
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, ertesiGun, firmaA, "Siber Güvenlik"));
        Assert.Empty(hatalar);
    }

    [Fact]
    public async Task Staj2_Staj1_bitmeden_baslayamaz()
    {
        var staj1 = GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.KomisyonOnayladi, firmaA, baslangic: Bugun.AddDays(35));
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, staj1.BitisTarihi, firmaB));
        Assert.Contains(hatalar, h => h.Contains("Staj 1 bittikten sonra başlamalıdır"));
    }

    [Fact]
    public async Task Staj2_icin_alti_yariyil_gerekir()
    {
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarili);
        ogrenci.TamamlananYariyil = 4; // 2. sınıf sonu: Staj 1 yapılabilir, Staj 2 yapılamaz
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60))), h => h.Contains("en az 6 yarıyıl"));
        Assert.DoesNotContain(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(300))), h => h.Contains("yarıyıl"));
    }

    [Fact]
    public async Task Basarisiz_Staj1_yapilmamis_sayilir()
    {
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarisiz);
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60))), h => h.Contains("önce Staj 1'inizin"));
        // Staj 1 ise yeniden yapılabilir
        Assert.Empty(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60))));
    }

    [Fact]
    public async Task Ayni_asama_icin_ikinci_aktif_basvuru_reddedilir()
    {
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarili);
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60))), h => h.Contains("zaten devam eden veya başarılı"));
    }

    // ---------------- 4 hafta kuralı (Yönerge 7-h) ----------------

    [Fact]
    public async Task Baslangica_dort_haftadan_az_kala_gonderilen_basvuru_reddedilir()
    {
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(27)));
        Assert.Contains(hatalar, h => h.Contains("en az 4 hafta önce"));
    }

    [Fact]
    public async Task Tam_dort_hafta_once_gonderilen_basvuru_kabul_edilir()
    {
        Assert.Empty(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(28))));
    }

    [Fact]
    public async Task Dort_hafta_kurali_taslak_kaydinda_uygulanmaz()
    {
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(10)), gonderim: false);
        Assert.DoesNotContain(hatalar, h => h.Contains("hafta önce"));
    }

    [Fact]
    public async Task Yonerge_degisirse_hafta_sayisi_ayardan_gelir()
    {
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(20));
        Assert.NotEmpty(await Kontrol(b, Ayar(minBasvuruOnceHafta: 4)));
        Assert.Empty(await Kontrol(b, Ayar(minBasvuruOnceHafta: 2)));
    }

    // ---------------- Diğer kurallar ----------------

    [Fact]
    public async Task Yirmi_is_gununden_kisa_staj_reddedilir()
    {
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), gun: 15));
        Assert.Contains(hatalar, h => h.Contains("en az 20 iş günü"));
    }

    [Theory]
    [InlineData(31)]
    [InlineData(45)]
    public async Task Otuz_is_gununden_uzun_staj_reddedilir(int gun)
    {
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), gun: gun));
        Assert.Contains(hatalar, h => h.Contains("en fazla 30 iş günü"));
    }

    [Theory]
    [InlineData(20)]
    [InlineData(30)]
    public async Task Yirmi_ile_otuz_is_gunu_arasi_staj_kabul_edilir(int gun) =>
        Assert.DoesNotContain(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), gun: gun)), h => h.Contains("iş günü"));

    [Fact]
    public async Task Ust_sinir_ayardan_degistirilebilir() =>
        Assert.DoesNotContain(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), gun: 35), Ayar(stajMaxGun: 40)), h => h.Contains("en fazla"));

    // ---------------- Dönem tutarlılığı (komisyon dönem açarken) ----------------

    private static AkademikDonem Donem(DateOnly bitis, DateOnly basvuruSon) => new()
    {
        AkademikYil = "2026-2027", DonemTipi = DonemTipi.Guz, BaslangicTarihi = new(2026, 9, 21), BitisTarihi = bitis, BasvuruSonTarihi = basvuruSon
    };

    [Fact]
    public void Son_basvurudan_sonra_staj_sigmayan_donem_reddedilir()
    {
        // 18.12.2026 son başvuru + 4 hafta = 15.01.2027 en erken başlangıç; 22.01.2027'ye kadar 20 iş günü sığmaz
        var hata = BasvuruKurallari.DonemSigmazsaHata(Donem(new(2027, 1, 22), new(2026, 12, 18)), Ayar(), TatilYok);
        Assert.NotNull(hata);
        Assert.Contains("15.01.2027", hata);
        Assert.Contains("en az 20 iş günü", hata);
    }

    [Theory]
    [InlineData(2027, 2, 26, 2026, 12, 18)] // düzeltilmiş demo Güz dönemi
    [InlineData(2027, 1, 22, 2026, 11, 20)] // son başvuru öne çekilirse de sığar
    public void Staj_sigan_donem_kabul_edilir(int y, int m, int d, int by, int bm, int bd) =>
        Assert.Null(BasvuruKurallari.DonemSigmazsaHata(Donem(new(y, m, d), new(by, bm, bd)), Ayar(), TatilYok));

    [Fact]
    public async Task Yeterli_yariyil_tamamlanmadan_basvuru_reddedilir()
    {
        ogrenci.TamamlananYariyil = 2;
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60))), h => h.Contains("yarıyıl"));
    }

    [Fact]
    public async Task Ayni_firmada_ayni_departmanda_ikinci_staj_reddedilir()
    {
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarili, firmaA, "Yazılım Geliştirme");
        var ayni = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60), firmaA, "  yazılım   geliştirme "));
        var farkli = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60), firmaA, "DevOps"));
        Assert.Contains(ayni, h => h.Contains("farklı departmanlarda"));
        Assert.Empty(farkli);
    }

    [Fact]
    public async Task Uygun_bulunmayan_firmaya_basvuru_reddedilir()
    {
        firmaB.OnayDurumu = FirmaOnayDurumu.UygunDegil;
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), firmaB)), h => h.Contains("uygun bulunmamıştır"));
    }

    [Theory]
    [InlineData(KurumTuru.Universite, KurumTuru.Universite, true)]
    [InlineData(KurumTuru.Universite, KurumTuru.Devlet, false)]
    [InlineData(KurumTuru.Devlet, KurumTuru.Devlet, false)]
    [InlineData(KurumTuru.Ozel, KurumTuru.Universite, false)]
    public async Task Stajlardan_yalnizca_biri_universite_kurumunda_yapilabilir(KurumTuru staj1Kurumu, KurumTuru staj2Kurumu, bool reddedilir)
    {
        firmaA.KurumTuru = staj1Kurumu;
        firmaB.KurumTuru = staj2Kurumu;
        GecmisStaj(StajAsamasi.Staj1, BasvuruDurumu.Basarili, firmaA);
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj2, Bugun.AddDays(60), firmaB));
        Assert.Equal(reddedilir, hatalar.Any(h => h.Contains("Madde 7-d")));
    }

    // ---------------- Dönem tarihleri ----------------

    [Fact]
    public async Task Evrak_eksik_basvuru_son_evrak_tarihine_kadar_yeniden_gonderilebilir()
    {
        donem.BasvuruSonTarihi = Bugun.AddDays(-1);
        donem.EvrakSonTarihi = Bugun.AddDays(5);
        var evrakEksik = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), durum: BasvuruDurumu.EvrakEksik));
        var taslak = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60)));
        Assert.Empty(evrakEksik);
        Assert.Contains(taslak, h => h.Contains("başvuru son tarihi"));
    }

    [Fact]
    public async Task Son_evrak_tarihi_gectiyse_evrak_eksik_basvuru_gonderilemez()
    {
        donem.BasvuruSonTarihi = Bugun.AddDays(-10);
        donem.EvrakSonTarihi = Bugun.AddDays(-1);
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60), durum: BasvuruDurumu.EvrakEksik));
        Assert.Contains(hatalar, h => h.Contains("son evrak gönderme tarihi"));
    }

    [Fact]
    public void En_erken_baslangic_donem_baslangicindan_ve_bildirim_suresinden_once_olamaz()
    {
        var d = new AkademikDonem { BaslangicTarihi = Bugun.AddDays(10), BitisTarihi = Bugun.AddDays(100) };
        Assert.Equal(Bugun.AddDays(28), BasvuruKurallari.EnErkenBaslangic(d, Ayar(), Bugun));

        d.BaslangicTarihi = Bugun.AddDays(60);
        Assert.Equal(Bugun.AddDays(60), BasvuruKurallari.EnErkenBaslangic(d, Ayar(), Bugun));

        d.BasvuruSonTarihi = Bugun.AddDays(80);
        Assert.Equal(Bugun.AddDays(81), BasvuruKurallari.EnErkenBaslangic(d, Ayar(), Bugun));
    }

    [Fact]
    public async Task Staj_son_basvuru_tarihinden_once_baslayamaz()
    {
        donem.BasvuruSonTarihi = Bugun.AddDays(60);
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(60))), h => h.Contains("son başvuru tarihinden"));
        Assert.DoesNotContain(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(61))), h => h.Contains("son başvuru tarihinden"));
    }

    // ---------------- 4. sınıf: devam zorunlu dersi kalmadıysa istediği zaman staj ----------------

    // Dönem aralığı dar tutulur: staj tarihleri aralığın dışında kalır
    private void DarDonem(DonemTipi tip = DonemTipi.Yaz)
    {
        donem.DonemTipi = tip;
        donem.BaslangicTarihi = Bugun.AddDays(200);
        donem.BitisTarihi = Bugun.AddDays(260);
        donem.BasvuruSonTarihi = Bugun.AddDays(-5);
        donem.EvrakSonTarihi = Bugun.AddDays(-1);
    }

    [Fact]
    public async Task Dorduncu_sinif_beyanla_donem_disinda_ve_son_basvuru_sonrasi_staj_yapabilir()
    {
        ogrenci.Sinif = 4;
        DarDonem();
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40));
        b.DevamZorunluDersYok = true;
        Assert.Empty(await Kontrol(b));
        Assert.Equal(StajDonemiTipi.DersDonemi, BasvuruKurallari.DonemTipiBelirle(b, donem, serbest: true));
    }

    [Fact]
    public async Task Beyan_olmadan_dorduncu_sinif_da_donem_araligina_bagli_kalir()
    {
        ogrenci.Sinif = 4;
        DarDonem();
        var hatalar = await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40)));
        Assert.Contains(hatalar, h => h.Contains("staj aralığında") && h.Contains("beyan ederek"));
        Assert.Contains(hatalar, h => h.Contains("başvuru son tarihi"));
    }

    [Fact]
    public async Task Ucuncu_sinifin_beyani_gecersizdir()
    {
        ogrenci.Sinif = 3;
        DarDonem();
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40));
        b.DevamZorunluDersYok = true;
        Assert.Contains(await Kontrol(b), h => h.Contains("staj aralığında"));
    }

    [Fact]
    public async Task Ders_doneminde_staj_yalnizca_beyanli_dorduncu_sinifa_aciktir()
    {
        donem.DonemTipi = DonemTipi.Guz;
        ogrenci.Sinif = 3;
        Assert.Contains(await Kontrol(Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40))), h => h.Contains("4. sınıf öğrencileri içindir"));

        ogrenci.Sinif = 4;
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40));
        Assert.Contains(await Kontrol(b), h => h.Contains("beyan etmeniz gerekir"));
        b.DevamZorunluDersYok = true;
        Assert.Empty(await Kontrol(b));
    }

    [Fact]
    public async Task Serbest_stajda_da_dort_hafta_kurali_gecerlidir()
    {
        ogrenci.Sinif = 4;
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(10));
        b.DevamZorunluDersYok = true;
        Assert.Contains(await Kontrol(b), h => h.Contains("hafta önce yapılmalıdır"));
    }

    [Fact]
    public void Yaz_araligindaki_serbest_staj_yaz_staji_sayilir()
    {
        var b = Basvuru(StajAsamasi.Staj1, Bugun.AddDays(40));
        Assert.Equal(StajDonemiTipi.YazTatili, BasvuruKurallari.DonemTipiBelirle(b, donem, serbest: true));
    }
}
