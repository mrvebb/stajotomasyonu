using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// Staj arşivi: işlemi tamamlanan stajlar yıllara göre; Bölüm başkanı (salt okunur)
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class ArsivController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index(ArsivFiltre filtre) =>
        View(await ArsivSorgusu.HazirlaAsync(db, filtre, "Bolum"));

    public async Task<IActionResult> Excel(ArsivFiltre filtre)
    {
        var ek = string.IsNullOrWhiteSpace(filtre.Yil) ? "" : $"-{filtre.Yil}";
        return File(ArsivSorgusu.Excel(await ArsivSorgusu.SatirlarAsync(db, filtre)), ExcelTablosu.IcerikTipi, $"staj-arsivi{ek}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }
}
