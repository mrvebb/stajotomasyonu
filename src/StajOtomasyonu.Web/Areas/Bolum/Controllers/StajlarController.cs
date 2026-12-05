using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// Tüm öğrencilerin tüm stajları (salt okunur): liste, Excel ve staj dosyasının tamamı
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class StajlarController(StajDbContext db, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index(TakipFiltre filtre)
    {
        var ayar = await ayarServisi.GetirAsync();
        return View(await TakipSorgusu.HazirlaAsync(db, filtre, ayar.ToplamGerekenGun));
    }

    public async Task<IActionResult> Excel(TakipFiltre filtre)
    {
        await TakipSorgusu.DonemiYilaUydurAsync(db, filtre);
        var satirlar = await db.StajBasvurulari.Filtrele(filtre).OrderByDescending(b => b.BaslangicTarihi).SatiraDonustur().ToListAsync();
        return File(TakipSorgusu.Excel(satirlar), ExcelTablosu.IcerikTipi, $"tum-stajlar-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> BasariliExcel(TakipFiltre filtre)
    {
        var stajlar = await TakipSorgusu.BasarililarAsync(db, filtre);
        return File(TakipSorgusu.BasariliExcel(stajlar), ExcelTablosu.IcerikTipi, $"basarili-stajlar-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || b.Durum == BasvuruDurumu.Taslak) return NotFound();
        return View(b);
    }
}
