using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// Fakülte Yönergesi 5-d: Pazar ve resmi tatiller sayılmaz; Cumartesi yalnızca belgelenirse sayılır.
public class IsGunuHesaplayiciTestleri
{
    private static readonly HashSet<DateOnly> TatilYok = [];

    [Fact]
    public void Pazartesiden_cumaya_bes_is_gunudur()
    {
        // 6-10 Temmuz 2026: Pazartesi-Cuma
        Assert.Equal(5, IsGunuHesaplayici.IsGunuSay(new(2026, 7, 6), new(2026, 7, 10), false, TatilYok));
    }

    [Fact]
    public void Pazar_hicbir_zaman_sayilmaz()
    {
        var pazar = new DateOnly(2026, 7, 12);
        Assert.Equal(DayOfWeek.Sunday, pazar.DayOfWeek);
        Assert.False(IsGunuHesaplayici.IsGunuMu(pazar, cumartesiDahil: true, TatilYok));
    }

    [Fact]
    public void Cumartesi_yalnizca_dahil_edildiginde_sayilir()
    {
        var cumartesi = new DateOnly(2026, 7, 11);
        Assert.False(IsGunuHesaplayici.IsGunuMu(cumartesi, false, TatilYok));
        Assert.True(IsGunuHesaplayici.IsGunuMu(cumartesi, true, TatilYok));
        // Bir tam hafta: Cumartesi dahilse 6, değilse 5 gün
        Assert.Equal(6, IsGunuHesaplayici.IsGunuSay(new(2026, 7, 6), new(2026, 7, 12), true, TatilYok));
        Assert.Equal(5, IsGunuHesaplayici.IsGunuSay(new(2026, 7, 6), new(2026, 7, 12), false, TatilYok));
    }

    [Fact]
    public void Resmi_tatil_dusulur()
    {
        // 15 Temmuz 2026 Çarşamba: Demokrasi ve Milli Birlik Günü
        var tatiller = new HashSet<DateOnly> { new(2026, 7, 15) };
        Assert.Equal(4, IsGunuHesaplayici.IsGunuSay(new(2026, 7, 13), new(2026, 7, 17), false, tatiller));
    }

    [Fact]
    public void Bitis_tarihi_yirminci_is_gunune_denk_gelir()
    {
        var baslangic = new DateOnly(2026, 7, 6);
        var bitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, 20, false, TatilYok);
        Assert.Equal(new DateOnly(2026, 7, 31), bitis); // 4 tam hafta
        Assert.Equal(20, IsGunuHesaplayici.IsGunuSay(baslangic, bitis, false, TatilYok));
    }

    [Fact]
    public void Bitis_tarihi_tatil_kadar_uzar()
    {
        var tatiller = new HashSet<DateOnly> { new(2026, 7, 15) };
        var bitis = IsGunuHesaplayici.BitisTarihiHesapla(new(2026, 7, 6), 20, false, tatiller);
        Assert.Equal(new DateOnly(2026, 8, 3), bitis); // bir gün kayar, hafta sonu atlanır
    }

    [Fact]
    public void Baslangic_bitisten_sonraysa_sifir_gun()
    {
        Assert.Equal(0, IsGunuHesaplayici.IsGunuSay(new(2026, 7, 10), new(2026, 7, 6), false, TatilYok));
    }
}
