using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Akademik dönemler: staj aralığı, başvuru, evrak ve rapor son tarihleri her yıl buradan ayarlanır
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class DonemlerController(StajDbContext db, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.AkademikDonemler.Include(d => d.Basvurular)
            .OrderByDescending(d => d.BaslangicTarihi).AsNoTracking().ToListAsync());

    public IActionResult Yeni() => View("Form", new DonemFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(DonemFormViewModel vm)
    {
        await DogrulaAsync(vm);
        if (!ModelState.IsValid) return View("Form", vm);
        var d = new AkademikDonem();
        Aktar(vm, d);
        db.AkademikDonemler.Add(d);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Dönem eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var d = await db.AkademikDonemler.FindAsync(id);
        if (d is null) return NotFound();
        return View("Form", new DonemFormViewModel
        {
            DonemID = id, AkademikYil = d.AkademikYil, DonemTipi = d.DonemTipi, BaslangicTarihi = d.BaslangicTarihi,
            BitisTarihi = d.BitisTarihi, BasvuruSonTarihi = d.BasvuruSonTarihi, EvrakSonTarihi = d.EvrakSonTarihi, RaporSonTarihi = d.RaporSonTarihi, AktifMi = d.AktifMi
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, DonemFormViewModel vm)
    {
        var d = await db.AkademikDonemler.FindAsync(id);
        if (d is null) return NotFound();
        vm.DonemID = id;
        await DogrulaAsync(vm);
        if (!ModelState.IsValid) return View("Form", vm);
        Aktar(vm, d);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Dönem güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task DogrulaAsync(DonemFormViewModel vm)
    {
        if (await db.AkademikDonemler.AnyAsync(d => d.AkademikYil == vm.AkademikYil && d.DonemTipi == vm.DonemTipi && d.DonemID != vm.DonemID))
            ModelState.AddModelError(nameof(vm.DonemTipi), "Bu akademik yıl için bu dönem zaten tanımlı.");

        // Tarihler girilmiş ve kendi içinde tutarlıysa: döneme en az bir staj sığmalı
        if (ModelState.IsValid && vm.BaslangicTarihi is not null && vm.BitisTarihi is not null && vm.BasvuruSonTarihi is not null)
        {
            var donem = new AkademikDonem
            {
                DonemTipi = vm.DonemTipi, BaslangicTarihi = vm.BaslangicTarihi.Value, BitisTarihi = vm.BitisTarihi.Value, BasvuruSonTarihi = vm.BasvuruSonTarihi.Value
            };
            if (BasvuruKurallari.DonemSigmazsaHata(donem, await ayarServisi.GetirAsync(), await ayarServisi.TatillerAsync()) is string hata)
                ModelState.AddModelError(nameof(vm.BitisTarihi), hata);
        }
    }

    private static void Aktar(DonemFormViewModel vm, AkademikDonem d)
    {
        d.AkademikYil = vm.AkademikYil.Trim();
        d.DonemTipi = vm.DonemTipi;
        d.BaslangicTarihi = vm.BaslangicTarihi!.Value;
        d.BitisTarihi = vm.BitisTarihi!.Value;
        d.BasvuruSonTarihi = vm.BasvuruSonTarihi!.Value;
        d.EvrakSonTarihi = vm.EvrakSonTarihi!.Value;
        d.RaporSonTarihi = vm.RaporSonTarihi!.Value;
        d.AktifMi = vm.AktifMi;
    }
}
