using System.Security.Claims;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Infrastructure;

// [Authorize(Roles = ...)] içinde kullanılabilmesi için sabit (const) rol adları
public static class Roller
{
    public const string Ogrenci = nameof(Rol.Ogrenci);
    public const string Komisyon = nameof(Rol.Komisyon);
    public const string IsyeriSorumlusu = nameof(Rol.IsyeriSorumlusu);
    public const string Kpto = nameof(Rol.Kpto);
    public const string BolumBaskani = nameof(Rol.BolumBaskani);

    // Her rolün paneli bir Area'dır. Komisyon ayrıca "Admin" area'sındaki yönetim sayfalarını kullanır.
    public static string AreaAdi(Rol rol) => rol switch
    {
        Rol.Ogrenci => "Ogrenci",
        Rol.Komisyon => "Komisyon",
        Rol.IsyeriSorumlusu => "Sorumlu",
        Rol.Kpto => "Kpto",
        Rol.BolumBaskani => "Bolum",
        _ => throw new ArgumentOutOfRangeException(nameof(rol))
    };
}

public static class OzelClaimler
{
    // Rol tablosundaki kimlik: OgrenciID / UyeID / SorumluID
    public const string ProfilID = "ProfilID";

    // Geçici şifreyle giren kullanıcı şifresini değiştirene kadar diğer sayfalara erişemez
    public const string SifreDegistirmeli = "SifreDegistirmeli";

    // Mezun öğrenci: menüde yalnızca görüntüleme sayfaları gösterilir (asıl engel MezunFiltresi'ndedir)
    public const string Mezun = "Mezun";
}

public static class ClaimsPrincipalUzantilari
{
    public static int KullaniciID(this ClaimsPrincipal u) =>
        int.Parse(u.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static int ProfilID(this ClaimsPrincipal u) =>
        int.Parse(u.FindFirstValue(OzelClaimler.ProfilID)!);

    public static Rol Rol(this ClaimsPrincipal u) =>
        Enum.Parse<Rol>(u.FindFirstValue(ClaimTypes.Role)!);

    public static string AdSoyad(this ClaimsPrincipal u) => u.Identity?.Name ?? "";
}
