using System.ComponentModel.DataAnnotations;
using System.Reflection;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Infrastructure;

public static class EnumUzantilari
{
    // [Display(Name = "...")] ile verilen Türkçe adı döndürür
    public static string GorunenAd(this Enum deger) =>
        deger.GetType().GetField(deger.ToString())?.GetCustomAttribute<DisplayAttribute>()?.GetName()
        ?? deger.ToString();

    // Faaliyet alanı "Diğer" ise elle yazılan metin, değilse listedeki adı
    public static string FaaliyetAdi(FaaliyetAlani alan, string? diger) =>
        alan == FaaliyetAlani.Diger && !string.IsNullOrWhiteSpace(diger) ? diger : alan.GorunenAd();

    public static string FaaliyetAlaniAdi(this Models.Entities.Firma f) => FaaliyetAdi(f.FaaliyetAlani, f.FaaliyetAlaniDiger);

    // Durum rozetlerinin renk sınıfı (site.css içindeki .rozet-*)
    public static string RozetSinifi(this BasvuruDurumu d) => d switch
    {
        BasvuruDurumu.Taslak => "rozet-gri",
        BasvuruDurumu.Gonderildi or BasvuruDurumu.Degerlendirmede or BasvuruDurumu.RaporTeslimEdildi => "rozet-mavi",
        BasvuruDurumu.EvrakEksik or BasvuruDurumu.DuzeltmeIstendi => "rozet-sari",
        BasvuruDurumu.KomisyonOnayladi or BasvuruDurumu.DevamEdiyor or BasvuruDurumu.Basarili => "rozet-yesil",
        BasvuruDurumu.Reddedildi or BasvuruDurumu.Basarisiz or BasvuruDurumu.IptalEdildi => "rozet-kirmizi",
        _ => "rozet-gri"
    };

    public static string RozetSinifi(this GunOnayDurumu d) => d switch
    {
        GunOnayDurumu.Onaylandi => "rozet-yesil",
        GunOnayDurumu.DuzeltmeIstendi => "rozet-sari",
        _ => "rozet-mavi"
    };
}
