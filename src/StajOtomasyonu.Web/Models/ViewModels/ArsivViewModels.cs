using Microsoft.AspNetCore.Mvc.Rendering;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Staj arşivi: işlemi tamamlanan (Başarılı / Başarısız / İptal) stajlar; öğrenci / yıl / şehir / kurum ile filtrelenir
public class ArsivFiltre
{
    public string? Yil { get; set; }
    public string? Ogrenci { get; set; }   // ad, soyad veya öğrenci numarası
    public string? Sehir { get; set; }
    public int? FirmaID { get; set; }
    public KurumTuru? KurumTuru { get; set; }
    public BasvuruDurumu? Sonuc { get; set; }
}

public record ArsivSatiri(
    int BasvuruID, string AkademikYil, string Donem, string OgrenciAdSoyad, string OgrenciNo, bool MezunMu,
    string FirmaAdi, string Sehir, KurumTuru KurumTuru, StajAsamasi StajAsamasi,
    DateOnly BaslangicTarihi, DateOnly BitisTarihi, BasvuruDurumu Durum, int? KabulEdilenGun, DateTime? ArsivTarihi, int EvrakSayisi);

public record ArsivYili(string AkademikYil, List<ArsivSatiri> Stajlar)
{
    public int Basarili => Stajlar.Count(s => s.Durum == BasvuruDurumu.Basarili);
    public int Basarisiz => Stajlar.Count(s => s.Durum == BasvuruDurumu.Basarisiz);
    public int Iptal => Stajlar.Count(s => s.Durum == BasvuruDurumu.IptalEdildi);
}

public class ArsivViewModel
{
    public ArsivFiltre Filtre { get; set; } = new();
    public List<ArsivYili> Yillar { get; set; } = [];
    public int Toplam => Yillar.Sum(y => y.Stajlar.Count);

    // Filtre seçenekleri yalnızca arşivdeki kayıtlardan gelir
    public List<string> TumYillar { get; set; } = [];
    public List<string> Sehirler { get; set; } = [];
    public List<SelectListItem> Firmalar { get; set; } = [];

    // Staj dosyasının açılacağı alan: "Komisyon" veya "Bolum"
    public string Alan { get; set; } = "Komisyon";
}
