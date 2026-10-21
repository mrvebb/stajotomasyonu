using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

public class SgkKurallariTestleri
{
    private static readonly DateOnly Bugun = new(2026, 10, 8);

    private static StajBasvurusu Staj(BasvuruDurumu durum, bool yurtDisi = false, DateOnly? giris = null, DateOnly? cikis = null) => new()
    {
        Durum = durum, Firma = new Firma { FirmaAdi = "F", Adres = "-", Sehir = "Konya", YurtDisiMi = yurtDisi },
        BaslangicTarihi = new(2026, 10, 12), BitisTarihi = new(2026, 11, 6), Departman = "-",
        SgkGirisTarihi = giris, SgkCikisTarihi = cikis
    };

    [Fact]
    public void Komisyon_onayindan_sonra_giris_beklenir()
    {
        Assert.True(SgkKurallari.GirisBekliyorMu(Staj(BasvuruDurumu.KomisyonOnayladi)));
        Assert.True(SgkKurallari.GirisBekliyorMu(Staj(BasvuruDurumu.DevamEdiyor)));
        Assert.False(SgkKurallari.GirisBekliyorMu(Staj(BasvuruDurumu.Gonderildi)));
        Assert.False(SgkKurallari.GirisBekliyorMu(Staj(BasvuruDurumu.IptalEdildi)));
    }

    [Fact]
    public void Yurt_disi_stajda_sgk_yapilmaz()
    {
        var b = Staj(BasvuruDurumu.KomisyonOnayladi, yurtDisi: true);
        Assert.False(SgkKurallari.GirisBekliyorMu(b));
        Assert.NotNull(SgkKurallari.GirisHatasi(b, b.BaslangicTarihi));
    }

    [Fact]
    public void Giris_son_gunu_staj_baslangicindan_bir_gun_oncedir() =>
        Assert.Equal(new DateOnly(2026, 10, 11), SgkKurallari.GirisSonGunu(Staj(BasvuruDurumu.KomisyonOnayladi)));

    [Theory]
    [InlineData(10, SgkAciliyet.Normal)]
    [InlineData(3, SgkAciliyet.Yaklasiyor)]
    [InlineData(0, SgkAciliyet.Yaklasiyor)]
    [InlineData(-1, SgkAciliyet.Gecikti)]
    public void Aciliyet(int kalanGun, SgkAciliyet beklenen) =>
        Assert.Equal(beklenen, SgkKurallari.Aciliyet(Bugun.AddDays(kalanGun), Bugun, 3));

    [Fact]
    public void Cikis_staj_bitince_yapilir_iptalde_hemen()
    {
        var suren = Staj(BasvuruDurumu.DevamEdiyor, giris: new(2026, 10, 12));
        Assert.True(SgkKurallari.CikisBekliyorMu(suren));
        Assert.False(SgkKurallari.CikisYapilabilirMi(suren, Bugun));
        Assert.True(SgkKurallari.CikisYapilabilirMi(suren, new(2026, 11, 6)));

        var iptal = Staj(BasvuruDurumu.IptalEdildi, giris: new(2026, 10, 12));
        iptal.IptalTarihi = new DateTime(2026, 10, 20, 15, 0, 0);
        Assert.True(SgkKurallari.CikisYapilabilirMi(iptal, new(2026, 10, 20)));
        Assert.Equal(new DateOnly(2026, 10, 20), SgkKurallari.OnerilenCikisTarihi(iptal));
        Assert.Equal(new DateOnly(2026, 10, 30), SgkKurallari.CikisSonGunu(iptal, 10));
    }

    [Fact]
    public void Tarih_kontrolleri()
    {
        var b = Staj(BasvuruDurumu.KomisyonOnayladi);
        Assert.Null(SgkKurallari.GirisHatasi(b, b.BaslangicTarihi));
        Assert.NotNull(SgkKurallari.GirisHatasi(b, null));
        Assert.NotNull(SgkKurallari.GirisHatasi(b, b.BitisTarihi.AddDays(1)));
        Assert.NotNull(SgkKurallari.CikisHatasi(b, b.BitisTarihi)); // giriş yokken çıkış olmaz

        b.SgkGirisTarihi = b.BaslangicTarihi;
        Assert.Null(SgkKurallari.CikisHatasi(b, b.BitisTarihi));
        Assert.NotNull(SgkKurallari.CikisHatasi(b, b.BaslangicTarihi.AddDays(-1)));
    }
}

public class SgkHatirlaticiTestleri
{
    [Fact]
    public async Task Yaklasan_giris_icin_gunde_bir_kez_hatirlatma_gider()
    {
        using var db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var sgk = new Kullanici { Email = "kpto@selcuk.edu.tr", SifreHash = "-", Rol = Rol.Kpto, Ad = "S", Soyad = "G" };
        var ogr = new Ogrenci { OgrenciNo = "233301001", TCKN = "10000000146", Kullanici = new Kullanici { Email = "o@x", SifreHash = "-", Rol = Rol.Ogrenci, Ad = "Ali", Soyad = "Can" } };
        var firma = new Firma { FirmaAdi = "F", Adres = "-", Sehir = "Konya" };
        var donem = new AkademikDonem { AkademikYil = "2026-2027", BaslangicTarihi = bugun, BitisTarihi = bugun.AddDays(200), BasvuruSonTarihi = bugun, RaporSonTarihi = bugun };
        StajBasvurusu B(int gunSonra) => new()
        {
            Ogrenci = ogr, Firma = firma, Donem = donem, Departman = "-", Durum = BasvuruDurumu.KomisyonOnayladi,
            BaslangicTarihi = bugun.AddDays(gunSonra), BitisTarihi = bugun.AddDays(gunSonra + 27)
        };
        db.AddRange(sgk, B(2), B(30)); // biri 2 gün sonra başlıyor, diğeri uzak
        db.SaveChanges();

        var ayar = new AyarServisi(db);
        Assert.Equal(1, await SgkHatirlatici.CalistirAsync(db, ayar, new BildirimServisi(db), bugun));
        Assert.Equal(0, await SgkHatirlatici.CalistirAsync(db, ayar, new BildirimServisi(db), bugun)); // tekrar gönderilmez
        Assert.Equal("SGK işe giriş yaklaşıyor", (await db.Bildirimler.SingleAsync()).Baslik);
    }
}
