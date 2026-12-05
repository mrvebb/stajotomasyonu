using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Komisyon tüm başvuruları görür, ıslak imzalı asıl nüshaların teslimini işaretler
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class BasvurularController(StajDbContext db, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index(TakipFiltre filtre)
    {
        var ayar = await ayarServisi.GetirAsync();
        return View(await TakipSorgusu.HazirlaAsync(db, filtre, ayar.ToplamGerekenGun));
    }

    public async Task<IActionResult> Excel(TakipFiltre filtre)
    {
        var vm = await TakipSorgusu.HazirlaAsync(db, filtre, 0);
        return File(TakipSorgusu.Excel(vm.Basvurular), ExcelTablosu.IcerikTipi, $"staj-basvurulari-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || b.Durum == BasvuruDurumu.Taslak) return NotFound();
        return View(b);
    }

    // Form 2'nin 2 asıl nüshası, Form 3/4'ün kapalı zarfı vb. komisyona ulaştığında işaretlenir
    [HttpPost]
    public async Task<IActionResult> AsilTeslim(int evrakId)
    {
        var e = await db.StajEvraklari.Include(x => x.EvrakTipi).FirstOrDefaultAsync(x => x.EvrakID == evrakId);
        if (e is null) return NotFound();
        if (!EvrakKodlari.AsilNushaGerekir(e.EvrakTipi.Kod))
        {
            TempData["Hata"] = $"{e.EvrakTipi.Ad} için asıl nüsha istenmez; sistemdeki dosya yeterlidir.";
            return RedirectToAction(nameof(Detay), new { id = e.BasvuruID });
        }
        e.AsilTeslimAlindiMi = !e.AsilTeslimAlindiMi;
        e.AsilTeslimTarihi = e.AsilTeslimAlindiMi ? DateTime.Now : null;
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{e.EvrakTipi.Ad}: asıl nüsha {(e.AsilTeslimAlindiMi ? "teslim alındı" : "teslimi geri alındı")}.";
        return RedirectToAction(nameof(Detay), new { id = e.BasvuruID });
    }
}
