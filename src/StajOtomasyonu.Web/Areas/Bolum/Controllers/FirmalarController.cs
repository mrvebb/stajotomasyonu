using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// Staj yapılan yerler: stajyer sayısı, başarı oranı, Form 4 puan ortalaması
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class FirmalarController(BolumRaporServisi rapor, AnketServisi anketServisi) : Controller
{
    public async Task<IActionResult> Index(string? yil, string? arama, FirmaOnayDurumu? onay, FaaliyetAlani? alan, string? siralama) =>
        View(await rapor.FirmaRaporuAsync(yil, arama, onay, alan, siralama));

    public async Task<IActionResult> Excel(string? yil, string? arama, FirmaOnayDurumu? onay, FaaliyetAlani? alan, string? siralama) =>
        File(BolumRaporServisi.FirmaExcel(await rapor.FirmaRaporuAsync(yil, arama, onay, alan, siralama)), ExcelTablosu.IcerikTipi, $"staj-yerleri-{DateTime.Now:yyyyMMdd}.xlsx");

    public async Task<IActionResult> Detay(int id, string? yil)
    {
        var vm = await rapor.FirmaDetayAsync(id, yil);
        if (vm is null) return NotFound();
        ViewBag.Yil = yil;
        ViewBag.Anket = await anketServisi.OzetAsync(id, isimli: true);   // yıldan bağımsız, tüm anketler
        ViewBag.Yillar = await rapor.YillarAsync();
        return View(vm);
    }
}
