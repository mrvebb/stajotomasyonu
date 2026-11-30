using Microsoft.AspNetCore.Mvc;

namespace StajOtomasyonu.Web.Controllers;

// Teknoloji Fakültesi giriş sayfası: sitenin ilk açılan sayfası ("/"). Soldaki listeden bölüm seçilir.
// - Bilgisayar Mühendisliği: bu uygulamanın staj sistemi (/bilgisayar, HomeController).
// - Ayrı kurulumu olan bölümler (Elektrik-Elektronik: src/StajOtomasyonu.Eem): kendi adresine gidilir. Adres
//   appsettings "Fakulte:BolumAdresleri:{kod}" ile değiştirilebilir; verilmezse yerel geliştirme/Docker portu kullanılır.
// - Henüz kurulumu olmayan bölümler: /bolumler/{kod} bilgi sayfası (/Bolum, bölüm başkanı panelinin adresidir).
public class FakulteController(IConfiguration config) : Controller
{
    public record BolumBilgisi(string Kod, string Ad, string Ikon, string Aciklama, string? VarsayilanAdres = null);

    public const string BilgisayarKodu = "bilgisayar";

    public static readonly BolumBilgisi[] Bolumler =
    [
        new(BilgisayarKodu, "Bilgisayar Mühendisliği", "bi-pc-display", "Staj başvurusu, staj defteri, değerlendirme ve sonuç işlemleri."),
        new("elektrik-elektronik", "Elektrik-Elektronik Mühendisliği", "bi-lightning-charge", "Staj başvurusu, staj defteri, değerlendirme ve sonuç işlemleri.", "http://localhost:5027/"),
        new("makine", "Makine Mühendisliği", "bi-gear-wide-connected", "Üretim ve organizasyon stajı başvurusu, staj defteri, değerlendirme ve sonuç işlemleri.", "http://localhost:5028/"),
        new("mekatronik", "Mekatronik Mühendisliği", "bi-robot", "Staj başvurusu, staj defteri, değerlendirme ve sonuç işlemleri.", "http://localhost:5029/"),
    ];

    // Bölüm bağlantısının adresi (sol menü ve kartlarda kullanılır)
    public static string Adres(BolumBilgisi b, IUrlHelper url, IConfiguration config)
    {
        if (b.Kod == BilgisayarKodu) return url.Action("Index", "Home")!;
        if (config[$"Fakulte:BolumAdresleri:{b.Kod}"] is { Length: > 0 } ayarli) return ayarli;
        return b.VarsayilanAdres ?? url.Action("Bolum", "Fakulte", new { kod = b.Kod })!;
    }

    [Route("")]
    public IActionResult Index() => View(Bolumler);

    [Route("bolumler/{kod}")]
    public IActionResult Bolum(string kod)
    {
        var bolum = Bolumler.FirstOrDefault(b => b.Kod == kod);
        if (bolum is null) return NotFound();
        var adres = Adres(bolum, Url, config);
        // Kurulumu olan bölüm kendi adresine yönlendirilir
        return adres == Url.Action("Bolum", "Fakulte", new { kod }) ? View(bolum) : Redirect(adres);
    }
}
