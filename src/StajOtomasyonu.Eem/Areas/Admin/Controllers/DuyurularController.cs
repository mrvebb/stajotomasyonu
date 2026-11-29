using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Anasayfada ve panellerde görünen "Genel Duyurular"
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class DuyurularController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Duyurular.Include(d => d.OlusturanKullanici).OrderByDescending(d => d.YayinTarihi).AsNoTracking().ToListAsync());

    public IActionResult Yeni() => View("Form", new DuyuruFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(DuyuruFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);
        db.Duyurular.Add(new Duyuru
        {
            Baslik = vm.Baslik.Trim(), Icerik = vm.Icerik.Trim(), YayindaMi = vm.YayindaMi, OlusturanKullaniciID = User.KullaniciID()
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = "Duyuru yayımlandı.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var d = await db.Duyurular.FindAsync(id);
        if (d is null) return NotFound();
        return View("Form", new DuyuruFormViewModel { DuyuruID = id, Baslik = d.Baslik, Icerik = d.Icerik, YayindaMi = d.YayindaMi });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, DuyuruFormViewModel vm)
    {
        var d = await db.Duyurular.FindAsync(id);
        if (d is null) return NotFound();
        vm.DuyuruID = id;
        if (!ModelState.IsValid) return View("Form", vm);
        d.Baslik = vm.Baslik.Trim();
        d.Icerik = vm.Icerik.Trim();
        d.YayindaMi = vm.YayindaMi;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Duyuru güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var d = await db.Duyurular.FindAsync(id);
        if (d is null) return NotFound();
        db.Duyurular.Remove(d);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Duyuru silindi.";
        return RedirectToAction(nameof(Index));
    }
}
