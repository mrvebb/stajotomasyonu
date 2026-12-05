using System.Security.Claims;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// İşlem geçmişine kayıt yazar. Kayıt ayrı bir veritabanı bağlamıyla yazılır; böylece işlemin kendi
// değişiklikleri etkilenmez. Kayıt yazılamazsa kullanıcının işlemi bozulmaz, yalnızca uyarı loglanır.
public class IslemGunlugu(IServiceScopeFactory kapsamlar, ILogger<IslemGunlugu> log)
{
    public const string Ziyaretci = "Ziyaretçi";

    // İsteği yapan kişi, rolü ve IP adresiyle yeni bir kayıt hazırlar
    public static IslemKaydi Hazirla(HttpContext ctx, string islem = "")
    {
        var u = ctx.User;
        var girisYapmis = u.Identity?.IsAuthenticated == true;
        return new IslemKaydi
        {
            Tarih = DateTime.Now,
            KullaniciID = girisYapmis && int.TryParse(u.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null,
            AdSoyad = girisYapmis ? Kisalt(u.Identity!.Name, 120) ?? Ziyaretci : Ziyaretci,
            Eposta = girisYapmis ? Kisalt(u.FindFirstValue(ClaimTypes.Email), 150) : null,
            Rol = girisYapmis && Enum.TryParse<Rol>(u.FindFirstValue(ClaimTypes.Role), out var rol) ? rol : null,
            IpAdresi = IpAdresi(ctx),
            Islem = islem
        };
    }

    public static string? IpAdresi(HttpContext ctx)
    {
        var ip = ctx.Connection.RemoteIpAddress;
        if (ip is null) return null;
        if (System.Net.IPAddress.IsLoopback(ip)) return "127.0.0.1";   // aynı bilgisayardan (::1)
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        return ip.ToString();
    }

    public static string? Kisalt(string? metin, int uzunluk) =>
        metin is null ? null : metin.Length <= uzunluk ? metin : metin[..uzunluk];

    public async Task YazAsync(IslemKaydi kayit)
    {
        kayit.Islem = Kisalt(kayit.Islem, 150)!;
        kayit.Hedef = Kisalt(kayit.Hedef, 250);
        kayit.Kaynak = Kisalt(kayit.Kaynak, 120);
        try
        {
            using var kapsam = kapsamlar.CreateScope();
            var db = kapsam.ServiceProvider.GetRequiredService<StajDbContext>();
            db.IslemKayitlari.Add(kayit);
            await db.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "İşlem geçmişine kayıt yazılamadı: {Islem}", kayit.Islem);
        }
    }

    // Giriş denemeleri (başarılı / hatalı) giriş sayfasından açıkça yazılır
    public Task GirisAsync(HttpContext ctx, Kullanici? kullanici, string eposta, bool basarili, string? not = null)
    {
        var k = Hazirla(ctx, basarili ? "Giriş yapıldı" : "Hatalı giriş denemesi" + (not is null ? "" : $" ({not})"));
        k.Basarili = basarili;
        k.Kaynak = "Hesap/Giris";
        if (kullanici is not null)
        {
            k.KullaniciID = kullanici.KullaniciID;
            k.AdSoyad = kullanici.AdSoyad;
            k.Rol = kullanici.Rol;
        }
        k.Eposta = Kisalt(kullanici?.Email ?? eposta, 150);
        return YazAsync(k);
    }
}
