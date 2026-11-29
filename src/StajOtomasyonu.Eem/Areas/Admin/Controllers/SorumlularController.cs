using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class SorumlularController(StajDbContext db, IPasswordHasher<Kullanici> hasher) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var q = db.IsyeriSorumlulari.Include(s => s.Kullanici).Include(s => s.Firma).Include(s => s.Basvurular).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(s => (s.Kullanici.Ad + " " + s.Kullanici.Soyad).Contains(a) || s.Firma.FirmaAdi.Contains(a) || s.Kullanici.Email.Contains(a));
        }
        ViewBag.Arama = arama;
        // Hiç giriş yapmamış (öğrencinin başvurusuyla açılmış) hesaplar önce listelenir
        return View(await q.OrderBy(s => s.Kullanici.SonGirisTarihi != null).ThenBy(s => s.Firma.FirmaAdi).AsNoTracking().ToListAsync());
    }

    public async Task<IActionResult> Yeni(int? firmaId)
    {
        var vm = new SorumluFormViewModel { FirmaID = firmaId };
        await FirmalariDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Yeni(SorumluFormViewModel vm)
    {
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", null))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (!ModelState.IsValid)
        {
            await FirmalariDoldurAsync(vm);
            return View("Form", vm);
        }

        var (kullanici, sifre) = KullanicilarController.HesapOlustur(vm, Rol.IsyeriSorumlusu, hasher);
        db.IsyeriSorumlulari.Add(new IsyeriSorumlusu
        {
            Kullanici = kullanici, FirmaID = vm.FirmaID!.Value, Unvan = vm.Unvan?.Trim(), MezuniyetBolumu = vm.MezuniyetBolumu!.Value,
            MezunUniversite = vm.MezunUniversite?.Trim(), MezuniyetYili = vm.MezuniyetYili
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = $"İşyeri sorumlusu eklendi. Geçici şifre: {sifre} (sorumluya iletiniz; ilk girişte değiştirilecek).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var s = await db.IsyeriSorumlulari.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.SorumluID == id);
        if (s is null) return NotFound();
        var vm = new SorumluFormViewModel
        {
            SorumluID = id, Ad = s.Kullanici.Ad, Soyad = s.Kullanici.Soyad, Email = s.Kullanici.Email, Telefon = s.Kullanici.Telefon,
            FirmaID = s.FirmaID, Unvan = s.Unvan, MezuniyetBolumu = s.MezuniyetBolumu,
            MezunUniversite = s.MezunUniversite, MezuniyetYili = s.MezuniyetYili
        };
        await FirmalariDoldurAsync(vm);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, SorumluFormViewModel vm)
    {
        var s = await db.IsyeriSorumlulari.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.SorumluID == id);
        if (s is null) return NotFound();
        vm.SorumluID = id;
        if (await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email ?? "", s.KullaniciID))
            ModelState.AddModelError(nameof(vm.Email), "Bu e-posta adresi başka bir hesapta kullanılıyor.");
        if (vm.FirmaID != s.FirmaID && await db.StajBasvurulari.AnyAsync(b => b.SorumluID == id && Services.Durumlar.SorumluTakip.Contains(b.Durum)))
            ModelState.AddModelError(nameof(vm.FirmaID), "Devam eden stajyeri olan sorumlunun firması değiştirilemez.");
        if (!ModelState.IsValid)
        {
            await FirmalariDoldurAsync(vm);
            return View("Form", vm);
        }

        KullanicilarController.HesapGuncelle(s.Kullanici, vm);
        s.FirmaID = vm.FirmaID!.Value;
        s.Unvan = vm.Unvan?.Trim();
        s.MezuniyetBolumu = vm.MezuniyetBolumu!.Value;
        s.MezunUniversite = vm.MezunUniversite?.Trim();
        s.MezuniyetYili = vm.MezuniyetYili;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Sorumlu bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task FirmalariDoldurAsync(SorumluFormViewModel vm) =>
        vm.Firmalar = await db.Firmalar.OrderBy(f => f.FirmaAdi)
            .Select(f => new SelectListItem(f.FirmaAdi, f.FirmaID.ToString(), f.FirmaID == vm.FirmaID)).ToListAsync();
}
