using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

// İş yeri sorumlusu firması adına staj ilanı yayınlar. Firmanın tüm sorumluları ilanları birlikte yönetir.
[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class IlanlarController(StajDbContext db, BildirimServisi bildirim) : Controller
{
    private int SorumluID => User.ProfilID();

    public async Task<IActionResult> Index()
    {
        var firma = await FirmaAsync();
        ViewBag.Firma = firma;
        var ilanlar = await db.StajIlanlari.Include(i => i.Firma).Include(i => i.Sorumlu).ThenInclude(s => s.Kullanici)
            .Where(i => i.FirmaID == firma.FirmaID)
            .OrderByDescending(i => i.OlusturmaTarihi)
            .AsNoTracking().ToListAsync();
        // İlan başına bekleyen ve kabul edilen başvuru sayısı
        ViewBag.BasvuruSayilari = (await db.IlanBasvurulari
                .Where(b => b.Ilan.FirmaID == firma.FirmaID)
                .GroupBy(b => b.IlanID)
                .Select(g => new
                {
                    IlanID = g.Key,
                    Bekleyen = g.Count(b => b.Durum == IlanBasvuruDurumu.Bekliyor),
                    Kabul = g.Count(b => b.Durum == IlanBasvuruDurumu.KabulEdildi)
                })
                .ToListAsync())
            .ToDictionary(x => x.IlanID, x => (x.Bekleyen, x.Kabul));
        return View(ilanlar);
    }

    public async Task<IActionResult> Yeni()
    {
        var firma = await FirmaAsync();
        ViewBag.Firma = firma;
        return View("Form", new IlanFormViewModel
        {
            FaaliyetAlani = firma.FaaliyetAlani,
            IletisimEposta = firma.Eposta,
            SonBasvuruTarihi = DateOnly.FromDateTime(DateTime.Today.AddMonths(1)),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Yeni(IlanFormViewModel vm)
    {
        var firma = await FirmaAsync();
        if (!ModelState.IsValid)
        {
            ViewBag.Firma = firma;
            return View("Form", vm);
        }

        var ilan = new StajIlani { FirmaID = firma.FirmaID, SorumluID = SorumluID };
        Aktar(vm, ilan);
        db.StajIlanlari.Add(ilan);
        await db.SaveChangesAsync();
        TempData["Basari"] = firma.OnayDurumu == FirmaOnayDurumu.Uygun
            ? "İlan yayınlandı. Öğrenciler Kurum Havuzu sayfasında görebilir."
            : "İlan kaydedildi. Kurumunuz staj komisyonunca uygun bulunduğunda öğrencilere görünecektir.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Duzenle(int id)
    {
        var ilan = await KendiIlaniAsync(id);
        if (ilan is null) return NotFound();
        ViewBag.Firma = ilan.Firma;
        return View("Form", new IlanFormViewModel
        {
            IlanID = id, Baslik = ilan.Baslik, Aciklama = ilan.Aciklama, Departman = ilan.Departman, FaaliyetAlani = ilan.FaaliyetAlani,
            StajTuru = ilan.StajTuru, Kontenjan = ilan.Kontenjan, BaslangicTarihi = ilan.BaslangicTarihi,
            SonBasvuruTarihi = ilan.SonBasvuruTarihi, IletisimEposta = ilan.IletisimEposta, YayindaMi = ilan.YayindaMi
        });
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, IlanFormViewModel vm)
    {
        var ilan = await KendiIlaniAsync(id);
        if (ilan is null) return NotFound();
        vm.IlanID = id;
        if (!ModelState.IsValid)
        {
            ViewBag.Firma = ilan.Firma;
            return View("Form", vm);
        }

        Aktar(vm, ilan);
        await db.SaveChangesAsync();
        TempData["Basari"] = "İlan güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> YayinDurumu(int id)
    {
        var ilan = await KendiIlaniAsync(id);
        if (ilan is null) return NotFound();
        ilan.YayindaMi = !ilan.YayindaMi;
        await db.SaveChangesAsync();
        TempData["Basari"] = ilan.YayindaMi ? "İlan yeniden yayına alındı." : "İlan yayından kaldırıldı.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var ilan = await KendiIlaniAsync(id);
        if (ilan is null) return NotFound();
        // Başvuru alınmış ilan silinmez: öğrencilerin başvuru geçmişi kaybolmasın
        if (await db.IlanBasvurulari.AnyAsync(b => b.IlanID == id))
        {
            TempData["Hata"] = "Bu ilana başvuru yapıldığı için silinemez. Yeni başvuru almamak için ilanı yayından kaldırabilirsiniz.";
            return RedirectToAction(nameof(Index));
        }
        db.StajIlanlari.Remove(ilan);
        await db.SaveChangesAsync();
        TempData["Basari"] = "İlan silindi.";
        return RedirectToAction(nameof(Index));
    }

    // ---------------- İlana başvuranlar: kabul / ret ----------------

    public async Task<IActionResult> Basvuranlar(int id)
    {
        var ilan = await KendiIlaniAsync(id);
        if (ilan is null) return NotFound();
        var basvurular = await db.IlanBasvurulari
            .Where(b => b.IlanID == id && b.Durum != IlanBasvuruDurumu.GeriCekildi)
            .Include(b => b.StajBasvurulari)
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.CevaplayanSorumlu).ThenInclude(s => s!.Kullanici)
            .AsNoTracking().ToListAsync();
        return View(new IlanBasvuranlarViewModel
        {
            Ilan = ilan,
            // Önce karar bekleyenler, sonra kabul edilenler, en son reddedilenler
            Basvurular = basvurular.OrderBy(b => b.Durum switch
            {
                IlanBasvuruDurumu.Bekliyor => 0,
                IlanBasvuruDurumu.KabulEdildi => 1,
                _ => 2
            }).ThenBy(b => b.BasvuruTarihi).ToList(),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Kabul(int id)
    {
        var basvuru = await KendiIlanBasvurusuAsync(id);
        if (basvuru is null) return NotFound();
        if (basvuru.Durum != IlanBasvuruDurumu.Bekliyor)
        {
            TempData["Hata"] = "Bu başvuru için zaten karar verilmiş ya da öğrenci başvurusunu geri çekmiş.";
            return RedirectToAction(nameof(Basvuranlar), new { id = basvuru.IlanID });
        }

        var kabulSayisi = await db.IlanBasvurulari.CountAsync(b => b.IlanID == basvuru.IlanID && b.Durum == IlanBasvuruDurumu.KabulEdildi);
        if (kabulSayisi >= basvuru.Ilan.Kontenjan)
        {
            TempData["Hata"] = $"İlanın kontenjanı ({basvuru.Ilan.Kontenjan} kişi) dolu. Daha fazla öğrenci almak için ilanı düzenleyip kontenjanı artırınız.";
            return RedirectToAction(nameof(Basvuranlar), new { id = basvuru.IlanID });
        }

        Cevapla(basvuru, IlanBasvuruDurumu.KabulEdildi, null);
        await bildirim.OgrenciyeAsync(basvuru.OgrenciID, "İlan başvurunuz kabul edildi",
            $"{basvuru.Ilan.Firma.FirmaAdi}, \"{basvuru.Ilan.Baslik}\" ilanına başvurunuzu kabul etti. Staj başvurunuzu hazırlayıp komisyona gönderebilirsiniz.",
            "/Ogrenci/FirmaHavuzu/Basvurularim");
        await db.SaveChangesAsync();

        TempData["Basari"] = kabulSayisi + 1 >= basvuru.Ilan.Kontenjan
            ? "Başvuru kabul edildi. Kontenjan doldu; ilan yeni başvuru almayacak."
            : "Başvuru kabul edildi. Öğrenci staj başvurusunu hazırlayıp komisyona gönderecek.";
        return RedirectToAction(nameof(Basvuranlar), new { id = basvuru.IlanID });
    }

    [HttpPost]
    public async Task<IActionResult> Reddet(int id, string? neden)
    {
        var basvuru = await KendiIlanBasvurusuAsync(id);
        if (basvuru is null) return NotFound();
        if (basvuru.Durum != IlanBasvuruDurumu.Bekliyor)
        {
            TempData["Hata"] = "Bu başvuru için zaten karar verilmiş ya da öğrenci başvurusunu geri çekmiş.";
            return RedirectToAction(nameof(Basvuranlar), new { id = basvuru.IlanID });
        }

        neden = string.IsNullOrWhiteSpace(neden) ? null : neden.Trim()[..Math.Min(500, neden.Trim().Length)];
        Cevapla(basvuru, IlanBasvuruDurumu.Reddedildi, neden);
        await bildirim.OgrenciyeAsync(basvuru.OgrenciID, "İlan başvurunuz sonuçlandı",
            $"{basvuru.Ilan.Firma.FirmaAdi}, \"{basvuru.Ilan.Baslik}\" ilanına başvurunuzu kabul etmedi.{(neden is null ? "" : $" Açıklama: {neden}")}",
            "/Ogrenci/FirmaHavuzu/Basvurularim");
        await db.SaveChangesAsync();

        TempData["Basari"] = "Başvuru reddedildi; öğrenciye bildirildi.";
        return RedirectToAction(nameof(Basvuranlar), new { id = basvuru.IlanID });
    }

    private void Cevapla(IlanBasvurusu basvuru, IlanBasvuruDurumu durum, string? not)
    {
        basvuru.Durum = durum;
        basvuru.CevapTarihi = DateTime.Now;
        basvuru.CevaplayanSorumluID = SorumluID;
        basvuru.CevapNotu = not;
    }

    private async Task<IlanBasvurusu?> KendiIlanBasvurusuAsync(int id)
    {
        var firmaId = await db.IsyeriSorumlulari.Where(s => s.SorumluID == SorumluID).Select(s => s.FirmaID).FirstAsync();
        return await db.IlanBasvurulari.Include(b => b.Ilan).ThenInclude(i => i.Firma)
            .FirstOrDefaultAsync(b => b.IlanBasvuruID == id && b.Ilan.FirmaID == firmaId);
    }

    private static void Aktar(IlanFormViewModel vm, StajIlani ilan)
    {
        ilan.Baslik = vm.Baslik.Trim();
        ilan.Aciklama = vm.Aciklama.Trim();
        ilan.Departman = vm.Departman.Trim();
        ilan.FaaliyetAlani = vm.FaaliyetAlani;
        ilan.StajTuru = vm.StajTuru;
        ilan.Kontenjan = vm.Kontenjan;
        ilan.BaslangicTarihi = vm.BaslangicTarihi;
        ilan.SonBasvuruTarihi = vm.SonBasvuruTarihi!.Value;
        ilan.IletisimEposta = string.IsNullOrWhiteSpace(vm.IletisimEposta) ? null : vm.IletisimEposta.Trim();
        ilan.YayindaMi = vm.YayindaMi;
    }

    private Task<Firma> FirmaAsync() =>
        db.IsyeriSorumlulari.Where(s => s.SorumluID == SorumluID).Select(s => s.Firma).AsNoTracking().FirstAsync();

    // Sorumlu, firmasının tüm ilanlarını yönetebilir
    private async Task<StajIlani?> KendiIlaniAsync(int id)
    {
        var firmaId = await db.IsyeriSorumlulari.Where(s => s.SorumluID == SorumluID).Select(s => s.FirmaID).FirstAsync();
        return await db.StajIlanlari.Include(i => i.Firma).FirstOrDefaultAsync(i => i.IlanID == id && i.FirmaID == firmaId);
    }
}
