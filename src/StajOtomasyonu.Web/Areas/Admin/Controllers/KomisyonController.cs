using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Bölüm Staj Komisyonu üyelerinin yönetimi
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class KomisyonController(StajDbContext db, IPasswordHasher<Kullanici> hasher) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.KomisyonUyeleri.Include(u => u.Kullanici).Include(u => u.Kararlar)
            .OrderBy(u => u.Gorev).ThenBy(u => u.Kullanici.Ad).AsNoTracking().ToListAsync());

    public IActionResult Yeni() => View("Form", new KomisyonUyesiFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(KomisyonUyesiFormViewModel vm)
    {
        await DogrulaAsync(vm, null);
        if (!ModelState.IsValid) return View("Form", vm);

        var (kullanici, sifre) = KullanicilarController.HesapOlustur(vm, Rol.Komisyon, hasher);
        db.KomisyonUyeleri.Add(new KomisyonUyesi { Kullanici = kullanici, Unvan = vm.Unvan.Trim(), Gorev = vm.Gorev });
        await db.SaveChangesAsync();
        TempData["Basari"] = $"Komisyon üyesi eklendi. Geçici şifre: {sifre}";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var u = await db.KomisyonUyeleri.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.UyeID == id);
        if (u is null) return NotFound();
        return View("Form", new KomisyonUyesiFormViewModel
        {
            UyeID = id, Ad = u.Kullanici.Ad, Soyad = u.Kullanici.Soyad, Email = u.Kullanici.Email, Telefon = u.Kullanici.Telefon,
            Unvan = u.Unvan, Gorev = u.Gorev
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, KomisyonUyesiFormViewModel vm)
    {
        var u = await db.KomisyonUyeleri.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.UyeID == id);
        if (u is null) return NotFound();
        vm.UyeID = id;
        await DogrulaAsync(vm, u);
        if (!ModelState.IsValid) return View("Form", vm);

        KullanicilarController.HesapGuncelle(u.Kullanici, vm);
        u.Unvan = vm.Unvan.Trim();
        u.Gorev = vm.Gorev;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Komisyon üyesi güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task DogrulaAsync(KomisyonUyesiFormViewModel vm, KomisyonUyesi? mevcut)
    {
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", mevcut?.KullaniciID))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");

        // Komisyonun tek bir aktif başkanı olur
        if (vm.Gorev == KomisyonGorevi.Baskan
            && await db.KomisyonUyeleri.AnyAsync(u => u.Gorev == KomisyonGorevi.Baskan && u.Kullanici.AktifMi && u.UyeID != vm.UyeID))
            ModelState.AddModelError(nameof(vm.Gorev), "Komisyonun zaten aktif bir başkanı var. Önce mevcut başkanın görevini değiştiriniz.");
    }
}
