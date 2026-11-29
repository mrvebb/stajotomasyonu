using System.ComponentModel.DataAnnotations;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Models.ViewModels;

public class SifreDegistirViewModel
{
    [Required(ErrorMessage = "Mevcut şifrenizi giriniz.")]
    [DataType(DataType.Password), Display(Name = "Mevcut Şifre")]
    public string MevcutSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [DataType(DataType.Password), Display(Name = "Yeni Şifre")]
    public string YeniSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifreyi tekrar giriniz.")]
    [DataType(DataType.Password), Display(Name = "Yeni Şifre (Tekrar)")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    public string YeniSifreTekrar { get; set; } = "";
}

public class ProfilViewModel
{
    public Kullanici Kullanici { get; set; } = null!;
    public SifreDegistirViewModel Sifre { get; set; } = new();

    [Display(Name = "Telefon"), StringLength(20)]
    public string? Telefon { get; set; }
}

// Öğrencinin giriş sayfasından kendi hesabını açması. E-posta numaradan üretilir.
public class OgrenciKayitViewModel
{
    [Required(ErrorMessage = "Ad zorunludur."), StringLength(50), Display(Name = "Ad")]
    public string Ad { get; set; } = "";

    [Required(ErrorMessage = "Soyad zorunludur."), StringLength(50), Display(Name = "Soyad")]
    public string Soyad { get; set; } = "";

    [Required(ErrorMessage = "Öğrenci numarası zorunludur."), Display(Name = "Öğrenci No")]
    public string OgrenciNo { get; set; } = "";

    [Required(ErrorMessage = "T.C. Kimlik No zorunludur."), StringLength(11, MinimumLength = 11, ErrorMessage = "T.C. Kimlik No 11 haneli olmalıdır."), Display(Name = "T.C. Kimlik No")]
    public string TCKN { get; set; } = "";

    // Tamamlanan yarıyıl kayıtta sorulmaz; sınıftan hesaplanır (Ogrenci.SiniftanYariyil)
    [Range(1, 4, ErrorMessage = "Sınıf 1-4 arasında olmalıdır."), Display(Name = "Sınıf")]
    public byte Sinif { get; set; } = 1;

    [StringLength(20), Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur."), DataType(DataType.Password), Display(Name = "Şifre")]
    public string Sifre { get; set; } = "";

    [Required(ErrorMessage = "Şifreyi tekrar giriniz."), DataType(DataType.Password), Display(Name = "Şifre (Tekrar)")]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    public string SifreTekrar { get; set; } = "";

    [Isaretlenmeli(ErrorMessage = "Devam etmek için bilgilerinizin doğruluğunu onaylayınız.")]
    [Display(Name = "Girdiğim bilgilerin doğru olduğunu, yanlış beyanın sorumluluğunun bana ait olduğunu onaylıyorum.")]
    public bool BeyanOnayi { get; set; }
}

public class SifremiUnuttumViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = "";
}

public class SifreSifirlaViewModel
{
    [Required]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "E-postanıza gelen 6 haneli kodu giriniz."), Display(Name = "Sıfırlama Kodu")]
    public string Kod { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifre zorunludur.")]
    [DataType(DataType.Password), Display(Name = "Yeni Şifre")]
    public string YeniSifre { get; set; } = "";

    [Required(ErrorMessage = "Yeni şifreyi tekrar giriniz.")]
    [DataType(DataType.Password), Display(Name = "Yeni Şifre (Tekrar)")]
    [Compare(nameof(YeniSifre), ErrorMessage = "Şifreler eşleşmiyor.")]
    public string YeniSifreTekrar { get; set; } = "";
}

public class EpostaDogrulaViewModel
{
    [Required]
    public string Email { get; set; } = "";

    [Required(ErrorMessage = "E-postanıza gelen 6 haneli kodu giriniz."), Display(Name = "Doğrulama Kodu")]
    public string Kod { get; set; } = "";
}
