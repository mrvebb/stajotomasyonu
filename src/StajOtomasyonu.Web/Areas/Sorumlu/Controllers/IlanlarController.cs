using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

// İşyeri sorumlusu firması adına staj ilanı yayınlar. Firmanın tüm sorumluları ilanları birlikte yönetir.
[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class IlanlarController(StajDbContext db) : Controller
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
            ? "İlan yayınlandı. Öğrenciler Firma Havuzu sayfasında görebilir."
            : "İlan kaydedildi. Firmanız staj komisyonunca uygun bulunduğunda öğrencilere görünecektir.";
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
            StajAsamasi = ilan.StajAsamasi, Kontenjan = ilan.Kontenjan, BaslangicTarihi = ilan.BaslangicTarihi,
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
        db.StajIlanlari.Remove(ilan);
        await db.SaveChangesAsync();
        TempData["Basari"] = "İlan silindi.";
        return RedirectToAction(nameof(Index));
    }

    private static void Aktar(IlanFormViewModel vm, StajIlani ilan)
    {
        ilan.Baslik = vm.Baslik.Trim();
        ilan.Aciklama = vm.Aciklama.Trim();
        ilan.Departman = vm.Departman.Trim();
        ilan.FaaliyetAlani = vm.FaaliyetAlani;
        ilan.StajAsamasi = vm.StajAsamasi;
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
