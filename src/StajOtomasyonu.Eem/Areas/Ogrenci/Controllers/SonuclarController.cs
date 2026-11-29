using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.OgrenciPaneli.Controllers;

[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class SonuclarController(StajDbContext db, AyarServisi ayarServisi, BildirimServisi bildirim) : Controller
{
    private int OgrenciID => User.ProfilID();

    public async Task<IActionResult> Index()
    {
        var stajlar = await db.StajBasvurulari
            .Where(b => b.OgrenciID == OgrenciID && b.Durum != BasvuruDurumu.Taslak)
            .Include(b => b.Firma).Include(b => b.Donem).Include(b => b.Itirazlar)
            .Include(b => b.Kararlar).ThenInclude(k => k.Uye).ThenInclude(u => u.Kullanici)
            .OrderBy(b => b.StajAsamasi).ThenByDescending(b => b.BaslangicTarihi)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.Ayar = await ayarServisi.GetirAsync();
        return View(stajlar);
    }

    // Yönerge 10-k: sonuca ilandan itibaren 1 hafta içinde dilekçe ile itiraz
    [HttpPost]
    public async Task<IActionResult> Itiraz(int basvuruId, string? metin)
    {
        var b = await db.StajBasvurulari.Include(x => x.Itirazlar).Include(x => x.Ogrenci).ThenInclude(o => o.Kullanici)
            .FirstOrDefaultAsync(x => x.BasvuruID == basvuruId && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();

        var ayar = await ayarServisi.GetirAsync();
        var hata = ItirazEngeli(b, ayar);
        if (hata is null && string.IsNullOrWhiteSpace(metin))
            hata = "İtiraz gerekçenizi yazınız.";
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index));
        }

        db.Itirazlar.Add(new Itiraz { BasvuruID = basvuruId, Metin = metin!.Trim() });
        await bildirim.KomisyonaAsync("Staj sonucuna itiraz",
            $"{b.Ogrenci.Kullanici.AdSoyad} – {b.StajAsamasi.GorunenAd()} sonucuna ({b.Durum.GorunenAd()}) itiraz etti.",
            "/Komisyon/Itirazlar");
        await db.SaveChangesAsync();

        TempData["Basari"] = "İtirazınız komisyona iletildi. Komisyon bir hafta içinde yazılı ve gerekçeli olarak sonuçlandıracaktır.";
        return RedirectToAction(nameof(Index));
    }

    public static string? ItirazEngeli(StajBasvurusu b, StajAyarlari ayar)
    {
        if (b.Durum != BasvuruDurumu.Basarisiz)
            return "Yalnızca 'Başarısız' sonuçlara itiraz edilebilir.";
        if (b.Itirazlar.Count > 0)
            return "Bu sonuca daha önce itiraz ettiniz.";
        if (b.SonucIlanTarihi is not DateTime ilan || DateTime.Now > ilan.AddDays(ayar.ItirazSuresiGun))
            return $"İtiraz süresi (sonuç ilanından itibaren {ayar.ItirazSuresiGun} gün) dolmuştur.";
        return null;
    }
}
