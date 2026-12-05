using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// Staj arşivi: yalnızca işlemi tamamlanan stajlar; öğrenci / yıl / şehir / kurum filtreleri; 10 yıl önceki kayıtlar
public class ArsivTestleri : IDisposable
{
    private readonly StajDbContext db;

    public ArsivTestleri()
    {
        db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

        var konya = new Firma { FirmaAdi = "Konya Yazılım", Adres = "-", Sehir = "Konya", KurumTuru = KurumTuru.Ozel };
        var ankara = new Firma { FirmaAdi = "Ankara Belediyesi Bilgi İşlem", Adres = "-", Sehir = "Ankara", KurumTuru = KurumTuru.Devlet };
        var d2016 = Donem("2015-2016", 2016);
        var d2026 = Donem("2025-2026", 2026);
        var ahmet = Ogrenci("123301015", "Ahmet", "Kaya", mezun: true);
        var merve = Ogrenci("233301047", "Merve", "Biçer");

        db.StajBasvurulari.AddRange(
            Staj(ahmet, konya, d2016, StajAsamasi.Staj1, BasvuruDurumu.Basarili),
            Staj(ahmet, ankara, d2016, StajAsamasi.Staj2, BasvuruDurumu.Basarisiz),
            Staj(merve, konya, d2026, StajAsamasi.Staj1, BasvuruDurumu.Basarili),
            Staj(merve, ankara, d2026, StajAsamasi.Staj2, BasvuruDurumu.DevamEdiyor),   // süren staj arşivde değil
            Staj(merve, konya, d2026, StajAsamasi.Staj2, BasvuruDurumu.IptalEdildi),
            Staj(merve, konya, d2026, StajAsamasi.Staj2, BasvuruDurumu.Taslak));
        db.SaveChanges();
    }

    public void Dispose() => db.Dispose();

    private static AkademikDonem Donem(string yil, int takvim) => new()
    {
        AkademikYil = yil, DonemTipi = DonemTipi.Yaz, BaslangicTarihi = new(takvim, 6, 15), BitisTarihi = new(takvim, 9, 19),
        BasvuruSonTarihi = new(takvim, 5, 24), EvrakSonTarihi = new(takvim, 6, 7), RaporSonTarihi = new(takvim, 9, 30)
    };

    private static Ogrenci Ogrenci(string no, string ad, string soyad, bool mezun = false) => new()
    {
        OgrenciNo = no, TCKN = Dogrulama.TcknTamamla("1" + no[^8..]), Sinif = 4, MezunMu = mezun,
        Kullanici = new Kullanici { Email = Dogrulama.OgrenciEpostasi(no), SifreHash = "-", Rol = Rol.Ogrenci, Ad = ad, Soyad = soyad }
    };

    private static StajBasvurusu Staj(Ogrenci o, Firma f, AkademikDonem d, StajAsamasi a, BasvuruDurumu durum) => new()
    {
        Ogrenci = o, Firma = f, Donem = d, StajAsamasi = a, Departman = "Yazılım", Durum = durum,
        BaslangicTarihi = d.BaslangicTarihi, BitisTarihi = d.BaslangicTarihi.AddDays(27), ToplamIsGunu = 20,
        SonucIlanTarihi = durum is BasvuruDurumu.Basarili or BasvuruDurumu.Basarisiz ? d.RaporSonTarihi.ToDateTime(TimeOnly.MinValue) : null,
        IptalTarihi = durum == BasvuruDurumu.IptalEdildi ? d.BaslangicTarihi.ToDateTime(TimeOnly.MinValue) : null
    };

    private Task<List<ArsivSatiri>> Ara(ArsivFiltre f) => ArsivSorgusu.SatirlarAsync(db, f);

    [Fact]
    public async Task Yalnizca_islemi_tamamlanan_stajlar_arsivdedir()
    {
        var hepsi = await Ara(new ArsivFiltre());
        Assert.Equal(4, hepsi.Count);
        Assert.All(hepsi, s => Assert.True(ArsivSorgusu.ArsivdeMi(s.Durum)));
        Assert.All(hepsi, s => Assert.NotNull(s.ArsivTarihi));
    }

    [Fact]
    public async Task On_yil_onceki_kayitlar_yila_gore_bulunur()
    {
        var eski = await Ara(new ArsivFiltre { Yil = "2015-2016" });
        Assert.Equal(2, eski.Count);
        Assert.All(eski, s => Assert.Equal("123301015", s.OgrenciNo));
        Assert.All(eski, s => Assert.True(s.MezunMu));
    }

    [Theory]
    [InlineData("Ahmet", 2)]
    [InlineData("233301047", 2)]
    [InlineData("Kaya", 2)]
    [InlineData("Yok Böyle", 0)]
    public async Task Ogrenci_ad_veya_numarasiyla_filtrelenir(string arama, int beklenen) =>
        Assert.Equal(beklenen, (await Ara(new ArsivFiltre { Ogrenci = arama })).Count);

    [Fact]
    public async Task Sehir_kurum_turu_ve_sonuca_gore_filtrelenir()
    {
        Assert.Single(await Ara(new ArsivFiltre { Sehir = "Ankara" }));
        Assert.Single(await Ara(new ArsivFiltre { KurumTuru = KurumTuru.Devlet }));
        Assert.Single(await Ara(new ArsivFiltre { Sonuc = BasvuruDurumu.IptalEdildi }));
        var konyaId = db.Firmalar.Single(f => f.Sehir == "Konya").FirmaID;
        Assert.Equal(3, (await Ara(new ArsivFiltre { FirmaID = konyaId })).Count);
    }
}

public class AkademikYillarTestleri
{
    [Fact]
    public void Kayitli_yillar_arasindaki_bosluklar_ve_su_anki_yil_doldurulur()
    {
        var yillar = StajOtomasyonu.Web.Infrastructure.AkademikYillar.Tamamla(["2015-2016", "2016-2017", "2023-2024", "2025-2026"], new DateTime(2026, 12, 5));
        Assert.Equal(12, yillar.Count);
        Assert.Equal("2026-2027", yillar[0]);
        Assert.Equal("2015-2016", yillar[^1]);
        Assert.Contains("2019-2020", yillar);
    }

    [Fact]
    public void Kayit_yoksa_yalnizca_su_anki_akademik_yil_gelir() =>
        Assert.Equal(["2025-2026"], StajOtomasyonu.Web.Infrastructure.AkademikYillar.Tamamla([], new DateTime(2026, 6, 1)));
}

public class SehirFiltresiTestleri
{
    [Fact]
    public void Filtrede_81_il_ve_kayitlardaki_yurt_disi_sehirler_listelenir()
    {
        var liste = StajOtomasyonu.Web.Infrastructure.Iller.FiltreListesi(["Konya", "Berlin", "İzmir", "Berlin"]);
        Assert.Equal(82, liste.Count);
        Assert.Equal("Berlin", liste[^1]);
        Assert.Contains("Zonguldak", liste);
    }
}
