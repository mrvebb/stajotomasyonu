using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// Bölüm başkanının genel bakış sayfası: başarı oranları, bekleyen işler, SGK ve dikkat gerektiren stajlar
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class PanelController(BolumRaporServisi rapor) : Controller
{
    public async Task<IActionResult> Index(string? yil) => View(await rapor.PanelAsync(yil));
}
