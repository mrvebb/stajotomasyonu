using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class OgrencilerController(BolumRaporServisi rapor) : Controller
{
    // Öğrenci listesi ortak "Mezuniyet Kontrolü" sayfasıdır
    public IActionResult Index() => RedirectToAction("Mezuniyet", "Raporlar", new { area = "" });

    public async Task<IActionResult> Detay(int id)
    {
        var vm = await rapor.OgrenciDetayAsync(id);
        return vm is null ? NotFound() : View(vm);
    }
}
