using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Firma kayıtları. Uygunluk kararını yalnızca staj komisyonu verir; firma bilgileri bu yönetim sayfasından düzenlenir.
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class FirmalarController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index(string? arama)
    {
        var q = db.Firmalar.Include(f => f.Sorumlular).Include(f => f.Basvurular).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama)) q = q.Where(f => f.FirmaAdi.Contains(arama.Trim()) || f.Sehir.Contains(arama.Trim()));
        ViewBag.Arama = arama;
        return View(await q.OrderBy(f => f.FirmaAdi).AsSplitQuery().AsNoTracking().ToListAsync());
    }

    public IActionResult Yeni() => View("Form", new FirmaFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(FirmaFormViewModel vm)
    {
        if (await db.Firmalar.AnyAsync(f => f.FirmaAdi == Dogrulama.BosluklariSadelestir(vm.FirmaAdi)))
            ModelState.AddModelError(nameof(vm.FirmaAdi), "Bu isimde bir kurum zaten kayıtlı.");
        FirmaFormuDogrula(vm);
        if (!ModelState.IsValid) return View("Form", vm);

        var firma = new Firma { OnayDurumu = FirmaOnayDurumu.Beklemede };
        Aktar(vm, firma);
        db.Firmalar.Add(firma);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kurum eklendi. Staj yeri uygunluğuna komisyon karar verecektir.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var f = await db.Firmalar.FindAsync(id);
        if (f is null) return NotFound();
        return View("Form", new FirmaFormViewModel
        {
            FirmaID = id, FirmaAdi = f.FirmaAdi, FaaliyetAlani = f.FaaliyetAlani, FaaliyetAlaniDiger = f.FaaliyetAlaniDiger, Sektor = f.Sektor, Adres = f.Adres, Sehir = f.Sehir,
            Ulke = f.Ulke, YurtDisiMi = f.YurtDisiMi, UniversiteKurumuMu = f.UniversiteKurumuMu, Telefon = f.Telefon, Eposta = f.Eposta,
            OnayDurumu = f.OnayDurumu
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, FirmaFormViewModel vm)
    {
        var f = await db.Firmalar.FindAsync(id);
        if (f is null) return NotFound();
        vm.FirmaID = id;
        vm.OnayDurumu = f.OnayDurumu;
        if (await db.Firmalar.AnyAsync(x => x.FirmaAdi == Dogrulama.BosluklariSadelestir(vm.FirmaAdi) && x.FirmaID != id))
            ModelState.AddModelError(nameof(vm.FirmaAdi), "Bu isimde bir kurum zaten kayıtlı.");
        FirmaFormuDogrula(vm);
        if (!ModelState.IsValid) return View("Form", vm);

        Aktar(vm, f);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kurum bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // "Diğer" faaliyet alanı yazılmalıdır. Yurt içi firmanın şehri 81 il listesinden olmalıdır (doğru yazımına çevrilir); ülke Türkiye'dir
    private void FirmaFormuDogrula(FirmaFormViewModel vm)
    {
        if (vm.FaaliyetAlani == FaaliyetAlani.Diger && string.IsNullOrWhiteSpace(vm.FaaliyetAlaniDiger))
            ModelState.AddModelError(nameof(vm.FaaliyetAlaniDiger), "\"Diğer\" seçtiyseniz faaliyet alanını yazınız.");
        if (vm.YurtDisiMi) return;
        vm.Ulke = "Türkiye";
        ModelState.Remove(nameof(vm.Ulke));
        if (Iller.Bul(vm.Sehir) is string il) vm.Sehir = il;
        else if (!string.IsNullOrWhiteSpace(vm.Sehir)) ModelState.AddModelError(nameof(vm.Sehir), "Listeden bir il seçiniz.");
    }

    private static void Aktar(FirmaFormViewModel vm, Firma f)
    {
        f.FirmaAdi = Dogrulama.BosluklariSadelestir(vm.FirmaAdi);
        f.FaaliyetAlani = vm.FaaliyetAlani;
        f.FaaliyetAlaniDiger = vm.FaaliyetAlani == FaaliyetAlani.Diger ? vm.FaaliyetAlaniDiger?.Trim() : null;
        f.Sektor = vm.Sektor?.Trim();
        f.Adres = vm.Adres.Trim();
        f.Sehir = vm.Sehir.Trim();
        f.Ulke = vm.Ulke.Trim();
        f.YurtDisiMi = vm.YurtDisiMi;
        f.UniversiteKurumuMu = vm.UniversiteKurumuMu;
        f.Telefon = vm.Telefon?.Trim();
        f.Eposta = vm.Eposta?.Trim();
    }
}
