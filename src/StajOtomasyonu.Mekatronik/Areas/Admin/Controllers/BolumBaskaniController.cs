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

// Tüm sistemi salt okunur izleyen bölüm başkanı hesapları
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class BolumBaskaniController(StajDbContext db, IPasswordHasher<Kullanici> hasher) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.Kullanicilar.Where(k => k.Rol == Rol.BolumBaskani).OrderBy(k => k.Ad).AsNoTracking().ToListAsync());

    public IActionResult Yeni() => View("Form", new BolumBaskaniFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(BolumBaskaniFormViewModel vm)
    {
        BirimAdiVer(vm);
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", null))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid) return View("Form", vm);

        var (kullanici, sifre) = KullanicilarController.HesapOlustur(vm, Rol.BolumBaskani, hasher);
        db.Kullanicilar.Add(kullanici);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"Bölüm başkanı hesabı açıldı. Geçici şifre: {sifre} (ilk girişte değiştirilecek).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciID == id && x.Rol == Rol.BolumBaskani);
        if (k is null) return NotFound();
        return View("Form", new BolumBaskaniFormViewModel { KullaniciID = id, Ad = k.Ad, Soyad = k.Soyad, Email = k.Email, Telefon = k.Telefon });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, BolumBaskaniFormViewModel vm)
    {
        var k = await db.Kullanicilar.FirstOrDefaultAsync(x => x.KullaniciID == id && x.Rol == Rol.BolumBaskani);
        if (k is null) return NotFound();
        vm.KullaniciID = id;
        BirimAdiVer(vm);
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", id))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid) return View("Form", vm);

        KullanicilarController.HesapGuncelle(k, vm);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Bölüm başkanı hesabı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Bölüm başkanlığı bir birim hesabıdır (KPTO gibi): kişi adı tutulmaz, her yerde "Bölüm Başkanı" görünür
    private void BirimAdiVer(BolumBaskaniFormViewModel vm)
    {
        vm.Ad = BolumBaskaniFormViewModel.BirimAdi;
        vm.Soyad = "";
        ModelState.Remove(nameof(vm.Ad));
        ModelState.Remove(nameof(vm.Soyad));
    }
}
