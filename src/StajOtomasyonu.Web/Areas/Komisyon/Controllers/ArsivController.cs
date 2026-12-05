using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Staj arşivi: işlemi tamamlanan stajlar yıllara göre; Komisyon (yönetim)
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class ArsivController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index(ArsivFiltre filtre) =>
        View(await ArsivSorgusu.HazirlaAsync(db, filtre, "Komisyon"));

    public async Task<IActionResult> Excel(ArsivFiltre filtre)
    {
        var ek = string.IsNullOrWhiteSpace(filtre.Yil) ? "" : $"-{filtre.Yil}";
        return File(ArsivSorgusu.Excel(await ArsivSorgusu.SatirlarAsync(db, filtre)), ExcelTablosu.IcerikTipi, $"staj-arsivi{ek}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }
}
