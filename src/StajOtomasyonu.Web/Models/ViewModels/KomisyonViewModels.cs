using Microsoft.AspNetCore.Mvc.Rendering;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

public class KomisyonBasvuruDetayViewModel
{
    public StajBasvurusu Basvuru { get; set; } = null!;
    public List<string> KuralUyarilari { get; set; } = [];
    public List<string> EksikEvraklar { get; set; } = [];
    public string? OnayEngeli { get; set; }
    public List<StajBasvurusu> OgrencininDigerStajlari { get; set; } = [];
    public Services.StajAyarlari Ayar { get; set; } = null!;
}

public class DegerlendirmeDetayViewModel
{
    public StajBasvurusu Basvuru { get; set; } = null!;
    public int FiiliGun { get; set; }
    public int DevamsizGun { get; set; }
    public bool YalnizcaBasarisiz { get; set; }
    public string? Form4Uyari { get; set; }
}

// Yıllara göre takip ve tüm başvurular listesi için ortak filtre
public class TakipFiltre
{
    public string? Yil { get; set; }
    public int? DonemID { get; set; }
    public BasvuruDurumu? Durum { get; set; }
    public StajAsamasi? Asama { get; set; }
    public string? Arama { get; set; }
    public string? Sehir { get; set; }
    public int? FirmaID { get; set; }
    public KurumTuru? KurumTuru { get; set; }
}

public record YilOzeti(string Yil, int Toplam, int Bekleyen, int Devam, int Basarili, int Basarisiz, int Iptal, int KabulGun);

public record OgrenciStajOzeti(string AdSoyad, string OgrenciNo, byte Sinif, BasvuruDurumu? Staj1, BasvuruDurumu? Staj2, int ToplamKabulGun);

public class TakipViewModel
{
    public TakipFiltre Filtre { get; set; } = new();
    public List<BasvuruSatiri> Basvurular { get; set; } = [];
    public List<string> Yillar { get; set; } = [];
    public List<SelectListItem> Donemler { get; set; } = [];
    public List<string> Sehirler { get; set; } = [];
    public List<SelectListItem> Firmalar { get; set; } = [];
    public List<YilOzeti> YilOzetleri { get; set; } = [];
    public List<OgrenciStajOzeti> Ogrenciler { get; set; } = [];
    public int GerekenToplamGun { get; set; }
}
