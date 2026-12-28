using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Staj yerlerinin uygunluk kararı (Bölüm Esasları Madde 3, Yönerge Madde 7)
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class FirmalarController(StajDbContext db, BildirimServisi bildirim, AnketServisi anketServisi) : Controller
{
    // durum: Beklemede (varsayılan), Uygun, UygunDegil veya "tumu"
    public async Task<IActionResult> Index(string durum = nameof(FirmaOnayDurumu.Beklemede), string? arama = null)
    {
        FirmaOnayDurumu? secili = Enum.TryParse<FirmaOnayDurumu>(durum, out var d0) ? d0 : null;
        var q = db.Firmalar.AsQueryable();
        if (secili is FirmaOnayDurumu d) q = q.Where(f => f.OnayDurumu == d);
        if (!string.IsNullOrWhiteSpace(arama)) q = q.Where(f => f.FirmaAdi.Contains(arama.Trim()) || f.Sehir.Contains(arama.Trim()));

        ViewBag.Durum = secili;
        ViewBag.Arama = arama;
        ViewBag.Sayilar = await db.Firmalar.GroupBy(f => f.OnayDurumu).ToDictionaryAsync(g => g.Key, g => g.Count());

        var firmalar = await q.OrderBy(f => f.FirmaAdi)
            .Select(f => new FirmaSatiri(f.FirmaID, f.FirmaAdi, f.FaaliyetAlani, f.Sehir, f.OnayDurumu, f.Sorumlular.Count, f.Basvurular.Count(b => b.Durum != BasvuruDurumu.Taslak), f.FaaliyetAlaniDiger))
            .ToListAsync();
        ViewBag.Puanlar = await anketServisi.PuanlarAsync();
        return View(firmalar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var firma = await db.Firmalar
            .Include(f => f.Sorumlular).ThenInclude(s => s.Kullanici)
            .Include(f => f.Basvurular.Where(b => b.Durum != BasvuruDurumu.Taslak)).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(f => f.Basvurular).ThenInclude(b => b.Donem)
            .AsSplitQuery().AsNoTracking()
            .FirstOrDefaultAsync(f => f.FirmaID == id);
        if (firma is null) return NotFound();
        ViewBag.Anket = await anketServisi.OzetAsync(id, isimli: true);
        return View(firma);
    }

    [HttpPost]
    public async Task<IActionResult> Karar(int id, FirmaOnayDurumu durum, string? aciklama, int? donusBasvuruId)
    {
        var firma = await db.Firmalar.FindAsync(id);
        if (firma is null) return NotFound();
        if (durum == FirmaOnayDurumu.UygunDegil && string.IsNullOrWhiteSpace(aciklama))
        {
            TempData["Hata"] = "Kurumun neden uygun bulunmadığını açıklayınız.";
            return donusBasvuruId is int bid ? RedirectToAction("Detay", "Basvurular", new { id = bid }) : RedirectToAction(nameof(Detay), new { id });
        }

        firma.OnayDurumu = durum;
        firma.OnayAciklamasi = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim();

        // Bu firmaya başvurusu inceleme bekleyen öğrenciler bilgilendirilir
        if (durum == FirmaOnayDurumu.UygunDegil)
        {
            var bekleyenler = await db.StajBasvurulari
                .Where(b => b.FirmaID == id && (b.Durum == BasvuruDurumu.Gonderildi || b.Durum == BasvuruDurumu.Taslak || b.Durum == BasvuruDurumu.EvrakEksik))
                .Select(b => new { b.OgrenciID, b.BasvuruID }).ToListAsync();
            foreach (var x in bekleyenler)
                await bildirim.OgrenciyeAsync(x.OgrenciID, "Staj yeri uygun bulunmadı",
                    $"\"{firma.FirmaAdi}\" komisyon tarafından staj yeri olarak uygun bulunmadı: {firma.OnayAciklamasi}",
                    $"/Ogrenci/Basvuru/Detay/{x.BasvuruID}");
        }

        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{firma.FirmaAdi}\" için karar kaydedildi: {durum.GorunenAd()}.";
        return donusBasvuruId is int basvuruId
            ? RedirectToAction("Detay", "Basvurular", new { id = basvuruId })
            : RedirectToAction(nameof(Detay), new { id });
    }
}

public record FirmaSatiri(int FirmaID, string FirmaAdi, FaaliyetAlani FaaliyetAlani, string Sehir, FirmaOnayDurumu OnayDurumu, int SorumluSayisi, int StajSayisi, string? FaaliyetAlaniDiger = null);
