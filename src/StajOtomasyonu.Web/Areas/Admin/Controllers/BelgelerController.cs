using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Anasayfadaki "Dosyalar" bölümü: yönergeler, form şablonları, rapor şablonları
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class BelgelerController(StajDbContext db, DosyaServisi dosyalar, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index() =>
        View((await db.Belgeler.AsNoTracking().ToListAsync())
            .OrderBy(b => (int)b.Kategori).ThenBy(b => b.Sira).ThenBy(b => b.Baslik).ToList());

    [HttpPost]
    public async Task<IActionResult> Yukle(string? baslik, BelgeKategorisi kategori, IFormFile? dosya, int? degistirilecekId)
    {
        var ayar = await ayarServisi.GetirAsync();
        var (hata, kayit) = await dosyalar.KaydetAsync(dosya, "belgeler", ayar, DosyaServisi.BelgeUzantilari);
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        // Var olan bir belgenin yeni sürümü yükleniyorsa eski dosya silinir, başlık ve sıra korunur
        var belge = degistirilecekId is int id ? await db.Belgeler.FindAsync(id) : null;
        if (belge is not null)
        {
            dosyalar.Sil(belge.DosyaYolu);
        }
        else
        {
            var ad = string.IsNullOrWhiteSpace(baslik) ? kayit!.DosyaAdi : baslik.Trim();
            var sonSira = await db.Belgeler.Where(b => b.Kategori == kategori).MaxAsync(b => (int?)b.Sira) ?? 0;
            belge = new Belge { Baslik = ad.Length > 200 ? ad[..200] : ad, Kategori = kategori, Sira = sonSira + 1 };
            db.Belgeler.Add(belge);
        }

        belge.DosyaYolu = kayit!.DosyaYolu;
        belge.IcerikTipi = kayit.IcerikTipi;
        belge.DosyaBoyutu = kayit.Boyut;
        belge.YuklenmeTarihi = DateTime.Now;
        // İndirilen dosyanın adı başlıktan oluşturulur (uzantı yüklenen dosyadan gelir)
        var uzanti = Path.GetExtension(kayit.DosyaAdi);
        belge.DosyaAdi = belge.Baslik.EndsWith(uzanti, StringComparison.OrdinalIgnoreCase) ? belge.Baslik : belge.Baslik + uzanti;

        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{belge.Baslik}\" yüklendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, string? baslik, BelgeKategorisi kategori, int sira, bool yayindaMi)
    {
        var belge = await db.Belgeler.FindAsync(id);
        if (belge is null) return NotFound();
        if (string.IsNullOrWhiteSpace(baslik))
        {
            TempData["Hata"] = "Belge adı boş olamaz.";
            return RedirectToAction(nameof(Index));
        }

        belge.Baslik = baslik.Trim()[..Math.Min(200, baslik.Trim().Length)];
        belge.Kategori = kategori;
        belge.Sira = sira;
        belge.YayindaMi = yayindaMi;
        var uzanti = Path.GetExtension(belge.DosyaYolu);
        belge.DosyaAdi = belge.Baslik.EndsWith(uzanti, StringComparison.OrdinalIgnoreCase) ? belge.Baslik : belge.Baslik + uzanti;
        await db.SaveChangesAsync();
        TempData["Basari"] = "Belge güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var belge = await db.Belgeler.FindAsync(id);
        if (belge is null) return NotFound();
        dosyalar.Sil(belge.DosyaYolu);
        db.Belgeler.Remove(belge);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"\"{belge.Baslik}\" silindi.";
        return RedirectToAction(nameof(Index));
    }
}
