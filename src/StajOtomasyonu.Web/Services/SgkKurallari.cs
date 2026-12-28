using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

public enum SgkAciliyet { Normal, Yaklasiyor, Gecikti }

// Zorunlu stajda öğrencinin iş kazası ve meslek hastalığı sigortasını üniversite yapar (5510 s. Kanun 5/b).
// Bildirgeler SGK E-Bildirge sisteminden KPTO tarafından verilir; sistem neyin, ne zamana kadar
// yapılacağını takip eder. b.Firma yüklü olmalıdır.
public static class SgkKurallari
{
    // Komisyon onayından sonra, staj başlamadan önce giriş yapılır
    public static readonly BasvuruDurumu[] GirisGerekenDurumlar = [BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor];

    // Yurt dışı stajlarda SGK primi üniversite tarafından karşılanmaz
    public static bool SgkGerekliMi(StajBasvurusu b) => !b.Firma.YurtDisiMi;

    public static bool GirisBekliyorMu(StajBasvurusu b) =>
        SgkGerekliMi(b) && b.SgkGirisTarihi is null && GirisGerekenDurumlar.Contains(b.Durum);

    public static bool CikisBekliyorMu(StajBasvurusu b) => b.SgkGirisTarihi is not null && b.SgkCikisTarihi is null;

    // Bildirge sigortalı çalışmaya başlamadan önce verilir: son gün, staj başlangıcından bir önceki gün
    public static DateOnly GirisSonGunu(StajBasvurusu b) => b.BaslangicTarihi.AddDays(-1);

    public const int EnFazlaEkGun = 60;

    // Sigortanın biteceği gün: staj bitişi + KPTO'nun eklediği gün. Staj bitiş tarihi değişmez.
    public static DateOnly SigortaBitisi(StajBasvurusu b) => b.BitisTarihi.AddDays(b.SgkEkGun);

    // KPTO sigorta bitişine gün ekleyebilir mi? (ekGun: staj bitişine eklenecek toplam gün; 0 eklemeyi kaldırır)
    public static string? UzatmaHatasi(StajBasvurusu b, int ekGun, string? neden)
    {
        if (!SgkGerekliMi(b)) return "Yurt dışı stajlarda sigorta üniversite tarafından yapılmaz.";
        if (b.SgkCikisTarihi is not null) return "SGK işten ayrılışı yapılmış; önce çıkış kaydını geri alınız.";
        if (b.Durum == BasvuruDurumu.IptalEdildi || !(GirisBekliyorMu(b) || CikisBekliyorMu(b)))
            return $"Bu stajın sigorta bitişi değiştirilemez (durum: {b.Durum.GorunenAd()}).";
        if (ekGun is < 0 or > EnFazlaEkGun) return $"Eklenecek gün 0 ile {EnFazlaEkGun} arasında olmalıdır.";
        if (ekGun > 0 && string.IsNullOrWhiteSpace(neden)) return "Sigorta bitişine gün ekleme nedenini yazınız.";
        return null;
    }

    // İptal edilen stajda iptal günü, diğerlerinde sigorta bitiş günü
    public static DateOnly OnerilenCikisTarihi(StajBasvurusu b)
    {
        if (b.Durum == BasvuruDurumu.IptalEdildi && b.IptalTarihi is DateTime iptal)
        {
            var gun = DateOnly.FromDateTime(iptal);
            return gun < b.BitisTarihi ? gun : b.BitisTarihi;
        }
        return SigortaBitisi(b);
    }

    // Çıkış bildirgesi, ayrılıştan sonra belirlenen süre içinde verilir
    public static DateOnly CikisSonGunu(StajBasvurusu b, int cikisSuresiGun) => OnerilenCikisTarihi(b).AddDays(cikisSuresiGun);

    // Ayrılış günü gelmemiş stajın çıkışı henüz yapılmaz (iptal hariç)
    public static bool CikisYapilabilirMi(StajBasvurusu b, DateOnly bugun) =>
        CikisBekliyorMu(b) && (b.Durum == BasvuruDurumu.IptalEdildi || OnerilenCikisTarihi(b) <= bugun);

    public static SgkAciliyet Aciliyet(DateOnly sonGun, DateOnly bugun, int uyariGun) =>
        sonGun < bugun ? SgkAciliyet.Gecikti
        : sonGun.DayNumber - bugun.DayNumber <= uyariGun ? SgkAciliyet.Yaklasiyor
        : SgkAciliyet.Normal;

    public static string? GirisHatasi(StajBasvurusu b, DateOnly? tarih)
    {
        if (!SgkGerekliMi(b)) return "Yurt dışı stajlarda SGK girişi yapılmaz.";
        if (!GirisGerekenDurumlar.Contains(b.Durum) && b.SgkGirisTarihi is null)
            return $"Bu staj için SGK girişi yapılamaz (durum: {b.Durum.GorunenAd()}).";
        if (tarih is not DateOnly t) return "Sigorta başlangıç tarihini giriniz.";
        if (t > b.BitisTarihi) return "Sigorta başlangıcı staj bitiş tarihinden sonra olamaz.";
        if (t < b.BaslangicTarihi.AddDays(-30)) return "Sigorta başlangıcı staj başlangıcından çok önce olamaz.";
        return null;
    }

    public static string? CikisHatasi(StajBasvurusu b, DateOnly? tarih)
    {
        if (b.SgkGirisTarihi is not DateOnly giris) return "Önce SGK girişini kaydediniz.";
        if (tarih is not DateOnly t) return "Sigorta bitiş (ayrılış) tarihini giriniz.";
        if (t < giris) return "Ayrılış tarihi sigorta başlangıcından önce olamaz.";
        return null;
    }
}
