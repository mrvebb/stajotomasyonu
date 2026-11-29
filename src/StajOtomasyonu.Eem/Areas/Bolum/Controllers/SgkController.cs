using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// SGK işe giriş / işten ayrılış takibi. Bildirgeleri KPTO işler; bölüm başkanı yalnızca izler.
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class SgkController(BolumRaporServisi rapor) : Controller
{
    public async Task<IActionResult> Index(string? sekme, string? yil, string? arama) => View(await rapor.SgkRaporuAsync(sekme, yil, arama));

    public async Task<IActionResult> Excel(string? sekme, string? yil, string? arama)
    {
        var vm = await rapor.SgkRaporuAsync(sekme, yil, arama);
        return File(BolumRaporServisi.SgkExcel(vm), ExcelTablosu.IcerikTipi, $"sgk-{vm.Sekme}-{DateTime.Now:yyyyMMdd}.xlsx");
    }
}
