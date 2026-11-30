using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Stajyerden sorumlu mühendis. Staj defteri günlerini onaylar ve Form 4'ü doldurur.
public class IsyeriSorumlusu
{
    public int SorumluID { get; set; }
    public int KullaniciID { get; set; }
    public int FirmaID { get; set; }
    public string? Unvan { get; set; }
    public MezuniyetBolumu MezuniyetBolumu { get; set; }

    // Mezun olduğu üniversite (komisyon, sorumlunun mühendislik mezuniyetini bununla değerlendirir)
    public string? MezunUniversite { get; set; }
    public short? MezuniyetYili { get; set; }

    // ör. "Selçuk Üniversitesi (2014)"; eski kayıtlarda üniversite boş olabilir
    public string UniversiteOzeti =>
        string.IsNullOrWhiteSpace(MezunUniversite) ? "Üniversite belirtilmedi" : MezunUniversite + (MezuniyetYili is null ? "" : $" ({MezuniyetYili})");

    public Kullanici Kullanici { get; set; } = null!;
    public Firma Firma { get; set; } = null!;
    public ICollection<StajBasvurusu> Basvurular { get; set; } = new List<StajBasvurusu>();
    public ICollection<IsyeriDegerlendirmesi> Degerlendirmeler { get; set; } = new List<IsyeriDegerlendirmesi>();
}
