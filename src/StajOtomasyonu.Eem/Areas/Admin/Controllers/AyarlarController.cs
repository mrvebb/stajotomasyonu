using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Staj gün sayıları, süre sınırları ve dosya kuralları
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class AyarlarController(StajDbContext db) : Controller
{
    // Sayı olmayan tek ayar
    private const string UzantiAnahtari = "IzinVerilenUzantilar";
    private const string OnekAnahtari = "OgrenciNoOneki";
    private static readonly string[] DesteklenenUzantilar = [".pdf", ".jpg", ".jpeg", ".png"];

    public async Task<IActionResult> Index() =>
        View(await db.SistemAyarlari.OrderBy(a => a.Anahtar).AsNoTracking().ToListAsync());

    [HttpPost]
    public async Task<IActionResult> Index(Dictionary<string, string> degerler)
    {
        var ayarlar = await db.SistemAyarlari.ToListAsync();
        var hatalar = new List<string>();

        foreach (var a in ayarlar)
        {
            if (!degerler.TryGetValue(a.Anahtar, out var yeni) || string.IsNullOrWhiteSpace(yeni)) continue;
            yeni = yeni.Trim();

            if (a.Anahtar == UzantiAnahtari)
            {
                var liste = yeni.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(u => u.ToLowerInvariant()).ToList();
                if (liste.Count == 0 || liste.Any(u => !DesteklenenUzantilar.Contains(u)))
                {
                    hatalar.Add($"Dosya türleri yalnızca şunlardan seçilebilir: {string.Join(", ", DesteklenenUzantilar)}");
                    continue;
                }
                a.Deger = string.Join(',', liste);
            }
            else if (a.Anahtar == OnekAnahtari)
            {
                if (yeni.Length is < 1 or > 8 || !yeni.All(char.IsAsciiDigit))
                    hatalar.Add($"{a.Aciklama}: 1-8 haneli, yalnızca rakamlardan oluşmalıdır.");
                else
                    a.Deger = yeni;
            }
            else if (!int.TryParse(yeni, out var sayi) || sayi < 0 || sayi > 365)
            {
                hatalar.Add($"{a.Aciklama ?? a.Anahtar}: 0-365 arasında bir sayı olmalıdır.");
            }
            else
            {
                a.Deger = sayi.ToString();
            }
        }

        if (hatalar.Count > 0)
        {
            TempData["Hatalar"] = string.Join('\n', hatalar);
            return RedirectToAction(nameof(Index));
        }

        await db.SaveChangesAsync();
        TempData["Basari"] = "Ayarlar kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
