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
public class OgrencilerController(StajDbContext db, IPasswordHasher<Kullanici> hasher, AyarServisi ayarServisi, DosyaServisi dosyalar) : Controller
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

    // ---------------- Excel'den toplu öğrenci ekleme ----------------

    public IActionResult ExcelYukle() => View();

    public IActionResult ExcelSablonu() => File(
        new ExcelTablosu("Öğrenciler").Basliklar(OgrenciAktarimi.SablonBasliklari).Olustur(), ExcelTablosu.IcerikTipi, "ogrenci-listesi-sablonu.xlsx");

    // Hatasız satırlar eklenir; hatalı ve zaten kayıtlı satırlar atlanıp nedeniyle gösterilir.
    // Geçici şifreler saklanmaz, yalnızca bu yanıtta gösterilir.
    [HttpPost]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public async Task<IActionResult> ExcelYukle(IFormFile? dosya, [FromServices] IslemGunlugu gunluk)
    {
        var ayar = await ayarServisi.GetirAsync();
        List<OgrenciSatiri> satirlar = [];
        var hata = await dosyalar.DogrulaAsync(dosya, ayar, [".xlsx"]);
        if (hata is null)
            try
            {
                await using var akis = dosya!.OpenReadStream();
                satirlar = OgrenciAktarimi.Coz(akis, ayar.BolumKodu);
            }
            catch (InvalidDataException ex) { hata = ex.Message; }
        if (hata is not null)
        {
            ModelState.AddModelError("", hata);
            return View();
        }

        var numaralar = (await db.Ogrenciler.Select(o => o.OgrenciNo).ToListAsync()).ToHashSet();
        var kimlikler = (await db.Ogrenciler.Select(o => o.TCKN).ToListAsync()).ToHashSet();
        var epostalar = (await db.Kullanicilar.Select(k => k.Email).ToListAsync()).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var vm = new OgrenciAktarimSonucu();
        foreach (var s in satirlar)
        {
            var eposta = Dogrulama.OgrenciEpostasi(s.OgrenciNo);
            if (numaralar.Contains(s.OgrenciNo)) { vm.ZatenKayitli.Add(s); continue; }
            if (s.Hatalar.Count == 0 && kimlikler.Contains(s.TCKN)) s.Hatalar.Add("Bu T.C. Kimlik No başka bir öğrencide kayıtlı.");
            if (s.Hatalar.Count == 0 && epostalar.Contains(eposta)) s.Hatalar.Add($"{eposta} adresi başka bir hesapta kullanılıyor.");
            if (s.Hatalar.Count > 0) { vm.Hatali.Add(s); continue; }

            var (kullanici, sifre) = KullanicilarController.HesapOlustur(
                new OgrenciFormViewModel { Ad = s.Ad, Soyad = s.Soyad, Email = eposta, Telefon = s.Telefon }, Rol.Ogrenci, hasher);
            db.Ogrenciler.Add(new Ogrenci
            {
                Kullanici = kullanici, OgrenciNo = s.OgrenciNo, TCKN = s.TCKN, Sinif = s.Sinif, TamamlananYariyil = s.TamamlananYariyil
            });
            vm.Eklenen.Add(new EklenenOgrenci(s.OgrenciNo, kullanici.AdSoyad, kullanici.Email, sifre));
        }
        await db.SaveChangesAsync();

        if (vm.Eklenen.Count > 0)
        {
            var excel = new ExcelTablosu("Giriş Bilgileri").Basliklar("Öğrenci No", "Ad Soyad", "E-posta", "Geçici Şifre");
            foreach (var e in vm.Eklenen) excel.Ekle(e.OgrenciNo, e.AdSoyad, e.Eposta, e.GeciciSifre);
            vm.GirisBilgileriExcel = Convert.ToBase64String(excel.Olustur());

            // Sonuç yönlendirme yerine sayfa olarak döndüğü için işlem geçmişine burada yazılır (bkz. IslemKaydiFiltresi)
            var kayit = IslemGunlugu.Hazirla(HttpContext, $"Excel listesinden {vm.Eklenen.Count} öğrenci eklendi");
            kayit.Kaynak = "Admin/Ogrenciler/ExcelYukle";
            await gunluk.YazAsync(kayit);
        }
        return View("ExcelSonuc", vm);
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
            && Dogrulama.OgrenciNoHatasi(vm.OgrenciNo, (await ayarServisi.GetirAsync()).BolumKodu) is string noHatasi)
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
