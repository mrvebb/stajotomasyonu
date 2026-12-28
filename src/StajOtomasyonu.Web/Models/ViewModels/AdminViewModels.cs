using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Kullanıcı hesabı olan kayıtların ortak alanları
public abstract class HesapFormu
{
    [Required(ErrorMessage = "Ad zorunludur."), StringLength(50), Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur."), StringLength(50), Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    [Required(ErrorMessage = "E-posta zorunludur."), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(150), Display(Name = "E-posta")]
    public string Email { get; set; } = "";

    [StringLength(20), Display(Name = "Telefon")]
    public string? Telefon { get; set; }
}

public class OgrenciFormViewModel : HesapFormu
{
    public int? OgrenciID { get; set; }

    [Required(ErrorMessage = "Öğrenci numarası zorunludur."), RegularExpression(@"^\d{9}$", ErrorMessage = "Öğrenci numarası 9 haneli olmalıdır (ör. 233301047)."), Display(Name = "Öğrenci No")]
    public string OgrenciNo { get; set; } = "";

    [Required(ErrorMessage = "T.C. Kimlik No zorunludur."), StringLength(11, MinimumLength = 11, ErrorMessage = "T.C. Kimlik No 11 haneli olmalıdır."), Display(Name = "T.C. Kimlik No")]
    public string TCKN { get; set; } = "";

    [Range(1, 4, ErrorMessage = "Sınıf 1-4 arasında olmalıdır."), Display(Name = "Sınıf")]
    public byte Sinif { get; set; } = 1;

    [Range(0, 14, ErrorMessage = "Yarıyıl 0-14 arasında olmalıdır."), Display(Name = "Tamamlanan Yarıyıl")]
    public byte TamamlananYariyil { get; set; }

    [Display(Name = "Mezun")]
    public bool MezunMu { get; set; }

    [Display(Name = "Mezuniyet Tarihi")]
    public DateOnly? MezuniyetTarihi { get; set; }
}

// Excel'den toplu öğrenci eklemenin sonucu
public class OgrenciAktarimSonucu
{
    public List<EklenenOgrenci> Eklenen { get; } = [];
    public List<Services.OgrenciSatiri> ZatenKayitli { get; } = [];
    public List<Services.OgrenciSatiri> Hatali { get; } = [];
    public string? GirisBilgileriExcel { get; set; }   // base64 .xlsx (sunucuda saklanmaz)
}

public record EklenenOgrenci(string OgrenciNo, string AdSoyad, string Eposta, string GeciciSifre);

public class SorumluFormViewModel : HesapFormu
{
    public int? SorumluID { get; set; }

    [Required(ErrorMessage = "Kurum seçiniz."), Display(Name = "Kurum")]
    public int? FirmaID { get; set; }

    [StringLength(100), Display(Name = "Unvan")]
    public string? Unvan { get; set; }

    [Required(ErrorMessage = "Mezuniyet bölümünü seçiniz."), Display(Name = "Mezun Olduğu Bölüm")]
    public MezuniyetBolumu? MezuniyetBolumu { get; set; }

    [Required(ErrorMessage = "Mezun olduğu üniversiteyi yazınız."), StringLength(150), Display(Name = "Mezun Olduğu Üniversite")]
    public string? MezunUniversite { get; set; }

    [Range(1950, 2100, ErrorMessage = "Geçerli bir mezuniyet yılı giriniz."), Display(Name = "Mezuniyet Yılı")]
    public short? MezuniyetYili { get; set; }

    public List<SelectListItem> Firmalar { get; set; } = [];
}

public class KomisyonUyesiFormViewModel : HesapFormu
{
    public int? UyeID { get; set; }

    [Required(ErrorMessage = "Unvan zorunludur."), StringLength(50), Display(Name = "Unvan")]
    public string Unvan { get; set; } = "";

    [Display(Name = "Komisyon Görevi")]
    public KomisyonGorevi Gorev { get; set; } = KomisyonGorevi.Uye;
}

public class FirmaFormViewModel
{
    public int? FirmaID { get; set; }

    [Required(ErrorMessage = "Kurum adı zorunludur."), StringLength(200), Display(Name = "Kurum Adı")]
    public string FirmaAdi { get; set; } = "";

    [Display(Name = "Faaliyet Alanı")]
    public FaaliyetAlani FaaliyetAlani { get; set; }

    [StringLength(100), Display(Name = "Faaliyet alanı (elle)")]
    public string? FaaliyetAlaniDiger { get; set; }

    [StringLength(100), Display(Name = "Sektör")]
    public string? Sektor { get; set; }

    [Required(ErrorMessage = "Adres zorunludur."), StringLength(500), Display(Name = "Adres")]
    public string Adres { get; set; } = "";

    [Required(ErrorMessage = "Şehir zorunludur."), StringLength(50), Display(Name = "Şehir")]
    public string Sehir { get; set; } = "";

    [Required(ErrorMessage = "Ülke zorunludur."), StringLength(50), Display(Name = "Ülke")]
    public string Ulke { get; set; } = "Türkiye";

    [Display(Name = "Yurt dışında")]
    public bool YurtDisiMi { get; set; }

    [Required(ErrorMessage = "Kurum türünü seçiniz."), Display(Name = "Kurum Türü")]
    public KurumTuru? KurumTuru { get; set; }

    [StringLength(20), Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(150), Display(Name = "E-posta")]
    public string? Eposta { get; set; }

    public FirmaOnayDurumu OnayDurumu { get; set; }
}

public class DonemFormViewModel : IValidatableObject
{
    public int? DonemID { get; set; }

    [Required(ErrorMessage = "Akademik yıl zorunludur."), RegularExpression(@"^\d{4}-\d{4}$", ErrorMessage = "Akademik yıl 2026-2027 biçiminde olmalıdır."), Display(Name = "Akademik Yıl")]
    public string AkademikYil { get; set; } = "";

    [Display(Name = "Dönem")]
    public DonemTipi DonemTipi { get; set; }

    [Required(ErrorMessage = "Zorunlu alan."), Display(Name = "Staj Başlangıç Tarihi")]
    public DateOnly? BaslangicTarihi { get; set; }

    [Required(ErrorMessage = "Zorunlu alan."), Display(Name = "Staj Bitiş Tarihi")]
    public DateOnly? BitisTarihi { get; set; }

    [Required(ErrorMessage = "Zorunlu alan."), Display(Name = "Başvuru Son Tarihi")]
    public DateOnly? BasvuruSonTarihi { get; set; }

    [Required(ErrorMessage = "Zorunlu alan."), Display(Name = "Son Evrak Gönderme Tarihi")]
    public DateOnly? EvrakSonTarihi { get; set; }

    [Required(ErrorMessage = "Zorunlu alan."), Display(Name = "Rapor Son Teslim Tarihi")]
    public DateOnly? RaporSonTarihi { get; set; }

    [Display(Name = "Başvuruya açık (aktif)")]
    public bool AktifMi { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (BitisTarihi < BaslangicTarihi)
            yield return new("Bitiş tarihi başlangıçtan önce olamaz.", [nameof(BitisTarihi)]);
        if (RaporSonTarihi < BitisTarihi)
            yield return new("Rapor son tarihi staj bitişinden önce olamaz.", [nameof(RaporSonTarihi)]);
        if (BasvuruSonTarihi > BitisTarihi)
            yield return new("Başvuru son tarihi staj bitişinden sonra olamaz.", [nameof(BasvuruSonTarihi)]);
        if (EvrakSonTarihi < BasvuruSonTarihi)
            yield return new("Son evrak gönderme tarihi başvuru son tarihinden önce olamaz.", [nameof(EvrakSonTarihi)]);
        if (EvrakSonTarihi > BitisTarihi)
            yield return new("Son evrak gönderme tarihi staj bitişinden sonra olamaz.", [nameof(EvrakSonTarihi)]);
    }
}

public class DuyuruFormViewModel
{
    public int? DuyuruID { get; set; }

    [Required(ErrorMessage = "Başlık zorunludur."), StringLength(200), Display(Name = "Başlık")]
    public string Baslik { get; set; } = "";

    [Required(ErrorMessage = "İçerik zorunludur."), Display(Name = "İçerik")]
    public string Icerik { get; set; } = "";

    [Display(Name = "Yayında")]
    public bool YayindaMi { get; set; } = true;
}

public class KptoPersoneliFormViewModel : HesapFormu
{
    public int? KullaniciID { get; set; }
}

public class BolumBaskaniFormViewModel : HesapFormu
{
    public const string BirimAdi = "Bölüm Başkanı";
    public int? KullaniciID { get; set; }
}
