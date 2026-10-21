using System.ComponentModel.DataAnnotations;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

public record HavuzFirmasi(int FirmaID, string FirmaAdi, FaaliyetAlani FaaliyetAlani, string? Sektor, string Sehir, bool YurtDisiMi,
    int StajyerSayisi, int BasariliSayisi, int AktifIlanSayisi);

public class FirmaHavuzuViewModel
{
    public string? Arama { get; set; }
    public string? Sehir { get; set; }
    public FaaliyetAlani? Alan { get; set; }
    public List<string> Sehirler { get; set; } = [];
    public List<HavuzFirmasi> Firmalar { get; set; } = [];
    public List<StajIlani> Ilanlar { get; set; } = [];
}

public class FirmaHavuzuDetayViewModel
{
    public Firma Firma { get; set; } = null!;
    public List<StajIlani> Ilanlar { get; set; } = [];
    public int StajyerSayisi { get; set; }
    public int BasariliSayisi { get; set; }
    public List<string> Departmanlar { get; set; } = [];
}

public class IlanFormViewModel : IValidatableObject
{
    public int? IlanID { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur."), StringLength(150), Display(Name = "İlan Başlığı")]
    public string Baslik { get; set; } = "";

    [Required(ErrorMessage = "Açıklama zorunludur."), StringLength(4000), Display(Name = "Açıklama (yapılacak işler, aranan bilgi ve beceriler)")]
    public string Aciklama { get; set; } = "";

    [Required(ErrorMessage = "Departman zorunludur."), StringLength(100), Display(Name = "Departman / Birim")]
    public string Departman { get; set; } = "";

    [Display(Name = "Faaliyet Alanı")]
    public FaaliyetAlani FaaliyetAlani { get; set; }

    [Display(Name = "Staj")]
    public StajAsamasi? StajAsamasi { get; set; }

    [Range(1, 100, ErrorMessage = "Kontenjan 1-100 arasında olmalıdır."), Display(Name = "Kontenjan")]
    public int Kontenjan { get; set; } = 1;

    [Display(Name = "Planlanan Başlangıç")]
    public DateOnly? BaslangicTarihi { get; set; }

    [Required(ErrorMessage = "Son başvuru tarihi zorunludur."), Display(Name = "Son Başvuru Tarihi")]
    public DateOnly? SonBasvuruTarihi { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(150), Display(Name = "Başvuru / İletişim E-postası")]
    public string? IletisimEposta { get; set; }

    [Display(Name = "Yayında")]
    public bool YayindaMi { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IlanID is null && SonBasvuruTarihi < DateOnly.FromDateTime(DateTime.Today))
            yield return new("Son başvuru tarihi geçmiş bir tarih olamaz.", [nameof(SonBasvuruTarihi)]);
        if (BaslangicTarihi is DateOnly b && SonBasvuruTarihi is DateOnly s && b < s)
            yield return new("Staj başlangıcı son başvuru tarihinden önce olamaz.", [nameof(BaslangicTarihi)]);
    }
}
