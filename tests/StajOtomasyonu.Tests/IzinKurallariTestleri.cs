using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// Hastalık/mazeret izninde izinli iş günleri stajın sonuna eklenir
public class IzinKurallariTestleri
{
    private static readonly HashSet<DateOnly> TatilYok = [];

    // 12.10.2026 Pazartesi – 06.11.2026 Cuma: 20 iş günü (Cumartesi/Pazar hariç; 29 Ekim tatil sayılmazsa)
    private static StajBasvurusu Staj(BasvuruDurumu durum = BasvuruDurumu.DevamEdiyor) => new()
    {
        Durum = durum, Departman = "-",
        BaslangicTarihi = new(2026, 10, 12), BitisTarihi = new(2026, 11, 6), ToplamIsGunu = 20
    };

    [Fact]
    public void Uc_gunluk_izin_bitisi_uc_is_gunu_uzatir()
    {
        var b = Staj();
        // 06.11 Cuma'dan sonraki 3 iş günü: 09, 10, 11 Kasım
        Assert.Equal(new DateOnly(2026, 11, 11), IzinKurallari.YeniBitisTarihi(b, 3, TatilYok));
    }

    [Fact]
    public void Uzatmada_hafta_sonu_ve_tatil_atlanir()
    {
        var b = Staj();
        var tatil = new HashSet<DateOnly> { new(2026, 11, 9) };
        // 09.11 tatil olduğundan 1 günlük izin 10.11'e uzatır
        Assert.Equal(new DateOnly(2026, 11, 10), IzinKurallari.YeniBitisTarihi(b, 1, tatil));
    }

    [Fact]
    public void Izin_gunleri_baslangictan_itibaren_is_gunleridir()
    {
        // 16.10 Cuma'dan 3 iş günü: 16, 19, 20 Ekim
        var gunler = IzinKurallari.IzinGunleri(new(2026, 10, 16), 3, false, TatilYok);
        Assert.Equal([new(2026, 10, 16), new(2026, 10, 19), new(2026, 10, 20)], gunler);
    }

    [Fact]
    public void Yalnizca_devam_eden_staja_izin_eklenir() =>
        Assert.NotNull(IzinKurallari.Hata(Staj(BasvuruDurumu.KomisyonOnayladi), new(2026, 10, 14), 2, "Grip", TatilYok));

    [Fact]
    public void Gecerli_izin_kabul_edilir() =>
        Assert.Null(IzinKurallari.Hata(Staj(), new(2026, 10, 14), 3, "Grip, 3 gün rapor", TatilYok));

    [Fact]
    public void Izin_staj_disinda_veya_hafta_sonunda_baslayamaz()
    {
        Assert.NotNull(IzinKurallari.Hata(Staj(), new(2026, 10, 9), 1, "x", TatilYok));   // staj başlamadan
        Assert.NotNull(IzinKurallari.Hata(Staj(), new(2026, 10, 17), 1, "x", TatilYok));  // Cumartesi
        Assert.NotNull(IzinKurallari.Hata(Staj(), new(2026, 10, 14), 0, "x", TatilYok));  // 0 gün
        Assert.NotNull(IzinKurallari.Hata(Staj(), new(2026, 10, 14), 2, " ", TatilYok));  // açıklama yok
    }

    [Fact]
    public void Izin_kalan_staj_gunlerinden_uzun_olamaz() =>
        // 05.11'den bitişe (06.11) 2 iş günü var
        Assert.NotNull(IzinKurallari.Hata(Staj(), new(2026, 11, 5), 3, "x", TatilYok));

    [Fact]
    public void Ayni_gune_ikinci_izin_eklenemez()
    {
        var b = Staj();
        b.Izinler.Add(new StajIzni { BaslangicTarihi = new(2026, 10, 14), GunSayisi = 2, Aciklama = "x" });
        Assert.NotNull(IzinKurallari.Hata(b, new(2026, 10, 15), 1, "x", TatilYok));
        Assert.Null(IzinKurallari.Hata(b, new(2026, 10, 16), 1, "x", TatilYok));
    }

    [Fact]
    public void Resmi_tatil_icin_izin_girilemez_cunku_zaten_izinlidir() =>
        Assert.Contains("resmi tatil", IzinKurallari.Hata(Staj(), new(2026, 10, 14), 1, "x", new HashSet<DateOnly> { new(2026, 10, 14) }));

    [Fact]
    public void Sonradan_eklenen_resmi_tatil_staji_bir_is_gunu_uzatir()
    {
        var b = Staj();
        var yeni = new HashSet<DateOnly> { new(2026, 10, 29) }; // Perşembe
        Assert.Equal(new DateOnly(2026, 11, 9), IzinKurallari.TatilUzatmasi(b, new(2026, 10, 29), TatilYok, yeni));
        // Uzatılmış bitişe kadar staj günü yine 20
        Assert.Equal(20, IsGunuHesaplayici.IsGunuSay(b.BaslangicTarihi, new(2026, 11, 9), false, yeni));
    }

    [Fact]
    public void Hafta_sonuna_veya_staj_disina_denk_gelen_tatil_staji_uzatmaz()
    {
        var b = Staj();
        Assert.Null(IzinKurallari.TatilUzatmasi(b, new(2026, 10, 18), TatilYok, new HashSet<DateOnly> { new(2026, 10, 18) })); // Pazar
        Assert.Null(IzinKurallari.TatilUzatmasi(b, new(2026, 11, 20), TatilYok, new HashSet<DateOnly> { new(2026, 11, 20) })); // staj sonrası
        Assert.Null(IzinKurallari.TatilUzatmasi(Staj(BasvuruDurumu.Basarili), new(2026, 10, 29), TatilYok, new HashSet<DateOnly> { new(2026, 10, 29) }));
    }

    [Fact]
    public void Sorumlunun_geldi_olarak_onayladigi_gun_izinli_sayilamaz()
    {
        var b = Staj();
        b.DefterGunleri.Add(new StajDefteriGunu
        {
            Tarih = new(2026, 10, 14), CalismaKonusu = "-", Icerik = "-",
            DevamDurumu = DevamDurumu.Geldi, SorumluOnayi = GunOnayDurumu.Onaylandi
        });
        Assert.NotNull(IzinKurallari.Hata(b, new(2026, 10, 14), 1, "x", TatilYok));
    }

    [Fact]
    public void Onay_bekleyen_talebin_gunleri_icin_ikinci_talep_gonderilemez()
    {
        var b = Staj();
        b.Izinler.Add(new StajIzni { Tur = IzinTuru.Mazeret, BaslangicTarihi = new(2026, 10, 14), GunSayisi = 2, Aciklama = "x", Durum = IzinDurumu.Bekliyor });
        Assert.NotNull(IzinKurallari.Hata(b, new(2026, 10, 15), 1, "x", TatilYok));
    }

    [Fact]
    public void Reddedilen_talebin_gunleri_icin_yeniden_talep_gonderilebilir()
    {
        var b = Staj();
        b.Izinler.Add(new StajIzni { Tur = IzinTuru.Mazeret, BaslangicTarihi = new(2026, 10, 14), GunSayisi = 2, Aciklama = "x", Durum = IzinDurumu.Reddedildi });
        Assert.Null(IzinKurallari.Hata(b, new(2026, 10, 15), 1, "x", TatilYok));
    }

    [Fact]
    public void Komisyon_onaylarken_talep_kendisiyle_cakismaz()
    {
        var b = Staj();
        var talep = new StajIzni { Tur = IzinTuru.Hastalik, BaslangicTarihi = new(2026, 10, 14), GunSayisi = 2, Aciklama = "Grip", Durum = IzinDurumu.Bekliyor };
        b.Izinler.Add(talep);
        Assert.NotNull(IzinKurallari.Hata(b, talep.BaslangicTarihi, talep.GunSayisi, talep.Aciklama, TatilYok));
        Assert.Null(IzinKurallari.Hata(b, talep.BaslangicTarihi, talep.GunSayisi, talep.Aciklama, TatilYok, haric: talep));
    }
}
