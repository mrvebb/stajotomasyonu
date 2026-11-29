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

// Stajyerlerin sigorta (SGK) işlemlerini ve staj ücreti dekontlarını takip eden KPTO personelinin hesapları
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class KptoPersoneliController(StajDbContext db, IPasswordHasher<Kullanici> hasher) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Kullanicilar.Where(k => k.Rol == Rol.Kpto).OrderBy(k => k.Ad).AsNoTracking().ToListAsync());

    public IActionResult Yeni() => View("Form", new KptoPersoneliFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(KptoPersoneliFormViewModel vm)
    {
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", null))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid) return View("Form", vm);

        var (kullanici, sifre) = KullanicilarController.HesapOlustur(vm, Rol.Kpto, hasher);
        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"KPTO personeli eklendi. Geçici şifre: {sifre} (ilk girişte değiştirilecek).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciID == id && x.Rol == Rol.Kpto);
        if (k is null) return NotFound();
        return View("Form", new KptoPersoneliFormViewModel { KullaniciID = id, Ad = k.Ad, Soyad = k.Soyad, Email = k.Email, Telefon = k.Telefon });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, KptoPersoneliFormViewModel vm)
    {
        var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciID == id && x.Rol == Rol.Kpto);
        if (k is null) return NotFound();
        vm.KullaniciID = id;
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", id))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid) return View("Form", vm);

        KullanicilarController.HesapGuncelle(k, vm);
        await db.SaveChangesAsync();
        TempData["Basari"] = "KPTO personeli güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
