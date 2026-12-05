using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// İşlem geçmişi (denetim kaydı): kim, hangi rolle, ne zaman, hangi IP'den, hangi işlemi yaptı. Yalnızca okunur.
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class IslemGecmisiController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index(IslemGecmisiFiltre filtre) =>
        View(await IslemGecmisiSorgusu.HazirlaAsync(db, filtre, "Bolum"));

    public async Task<IActionResult> Excel(IslemGecmisiFiltre filtre) =>
        File(IslemGecmisiSorgusu.Excel(await IslemGecmisiSorgusu.ExcelKayitlariAsync(db, filtre)), ExcelTablosu.IcerikTipi,
            $"islem-gecmisi-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
}
