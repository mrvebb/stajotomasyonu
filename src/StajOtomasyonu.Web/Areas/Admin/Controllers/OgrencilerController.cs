using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class OgrencilerController(StajDbContext db, IPasswordHasher<Kullanici> hasher, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index(string? arama, byte? sinif)
    {
        var q = db.Ogrenciler.Include(o => o.Kullanici).Include(o => o.Basvurular).AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(o => (o.Kullanici.Ad + " " + o.Kullanici.Soyad).Contains(a) || o.OgrenciNo.Contains(a) || o.Kullanici.Email.Contains(a));
        }
        if (sinif is byte s) q = q.Where(o => o.Sinif == s);

        ViewBag.Arama = arama;
        ViewBag.Sinif = sinif;
        return View(await q.OrderBy(o => o.OgrenciNo).AsNoTracking().ToListAsync());
    }

    public IActionResult Yeni() => View("Form", new OgrenciFormViewModel());

    [HttpPost]
    public async Task<IActionResult> Yeni(OgrenciFormViewModel vm)
    {
        await DogrulaAsync(vm, null);
        if (!ModelState.IsValid) return View("Form", vm);

        var (kullanici, sifre) = KullanicilarController.HesapOlustur(vm, Rol.Ogrenci, hasher);
        db.Ogrenciler.Add(new Ogrenci
        {
            Kullanici = kullanici, OgrenciNo = vm.OgrenciNo.Trim(), TCKN = vm.TCKN.Trim(), Sinif = vm.Sinif, TamamlananYariyil = vm.TamamlananYariyil,
            MezunMu = vm.MezunMu, MezuniyetTarihi = vm.MezunMu ? vm.MezuniyetTarihi : null
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = $"Öğrenci eklendi. Geçici şifre: {sifre} (ilk girişte değiştirilecek).";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var o = await db.Ogrenciler.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.OgrenciID == id);
        if (o is null) return NotFound();
        return View("Form", new OgrenciFormViewModel
        {
            OgrenciID = id, Ad = o.Kullanici.Ad, Soyad = o.Kullanici.Soyad, Email = o.Kullanici.Email, Telefon = o.Kullanici.Telefon,
            OgrenciNo = o.OgrenciNo, TCKN = o.TCKN, Sinif = o.Sinif, TamamlananYariyil = o.TamamlananYariyil,
            MezunMu = o.MezunMu, MezuniyetTarihi = o.MezuniyetTarihi
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, OgrenciFormViewModel vm)
    {
        var o = await db.Ogrenciler.Include(x => x.Kullanici).FirstOrDefaultAsync(x => x.OgrenciID == id);
        if (o is null) return NotFound();
        vm.OgrenciID = id;
        await DogrulaAsync(vm, o);
        if (!ModelState.IsValid) return View("Form", vm);

        KullanicilarController.HesapGuncelle(o.Kullanici, vm);
        o.OgrenciNo = vm.OgrenciNo.Trim();
        o.TCKN = vm.TCKN.Trim();
        o.Sinif = vm.Sinif;
        o.TamamlananYariyil = vm.TamamlananYariyil;
        o.MezunMu = vm.MezunMu;
        o.MezuniyetTarihi = vm.MezunMu ? vm.MezuniyetTarihi : null;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Öğrenci bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Detay(int id)
    {
        var o = await db.Ogrenciler.Include(x => x.Kullanici)
            .Include(x => x.Basvurular).ThenInclude(b => b.Firma)
            .Include(x => x.Basvurular).ThenInclude(b => b.Donem)
            .AsNoTracking().FirstOrDefaultAsync(x => x.OgrenciID == id);
        return o is null ? NotFound() : View(o);
    }

    private async Task DogrulaAsync(OgrenciFormViewModel vm, Ogrenci? mevcut)
    {
        // Öğrenci e-postası elle girilmez; numaradan üretilir (numara@ogr.selcuk.edu.tr)
        ModelState.Remove(nameof(vm.Email));
        vm.Email = Dogrulama.OgrenciEpostasi(vm.OgrenciNo ?? "");

        // Numara kuralı yalnızca yeni kayıtta veya numara değiştirildiğinde uygulanır (eski kayıtlar düzenlenebilsin)
        if (ModelState.GetFieldValidationState(nameof(vm.OgrenciNo)) != Microsoft.AspNetCore.Mvc.ModelBinding.ModelValidationState.Invalid
            && (mevcut is null || mevcut.OgrenciNo != vm.OgrenciNo?.Trim())
            && Dogrulama.OgrenciNoHatasi(vm.OgrenciNo, (await ayarServisi.GetirAsync()).OgrenciNoOneki) is string noHatasi)
            ModelState.AddModelError(nameof(vm.OgrenciNo), noHatasi);
        if (!Dogrulama.TcknGecerliMi(vm.TCKN?.Trim()))
            ModelState.AddModelError(nameof(vm.TCKN), "Geçerli bir T.C. Kimlik No giriniz.");
        if (!string.IsNullOrWhiteSpace(vm.Email) && await KullanicilarController.EmailKullaniliyorMuAsync(db, vm.Email, mevcut?.KullaniciID))
            ModelState.AddModelError(nameof(vm.OgrenciNo), $"{vm.Email} adresi başka bir hesapta kullanılıyor.");
        if (!string.IsNullOrWhiteSpace(vm.OgrenciNo) && await db.Ogrenciler.AnyAsync(o => o.OgrenciNo == vm.OgrenciNo.Trim() && o.OgrenciID != vm.OgrenciID))
            ModelState.AddModelError(nameof(vm.OgrenciNo), "Bu öğrenci numarası zaten kayıtlı.");
        if (!string.IsNullOrWhiteSpace(vm.TCKN) && await db.Ogrenciler.AnyAsync(o => o.TCKN == vm.TCKN.Trim() && o.OgrenciID != vm.OgrenciID))
            ModelState.AddModelError(nameof(vm.TCKN), "Bu T.C. Kimlik No zaten kayıtlı.");
        if (vm.MezunMu && vm.MezuniyetTarihi is null)
            ModelState.AddModelError(nameof(vm.MezuniyetTarihi), "Mezun öğrencinin mezuniyet tarihini giriniz.");
    }
}
