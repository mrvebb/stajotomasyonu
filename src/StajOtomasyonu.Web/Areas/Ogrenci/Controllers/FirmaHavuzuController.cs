using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.OgrenciPaneli.Controllers;

// Komisyonun staj yeri olarak uygun bulduğu firmalar ve bu firmaların yayındaki staj ilanları
[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class FirmaHavuzuController(StajDbContext db) : Controller
{
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> Index(string? arama, string? sehir, FaaliyetAlani? alan)
    {
        var bugun = Bugun;
        var q = db.Firmalar.Where(f => f.OnayDurumu == FirmaOnayDurumu.Uygun);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(f => f.FirmaAdi.Contains(a) || (f.Sektor != null && f.Sektor.Contains(a)));
        }
        if (!string.IsNullOrWhiteSpace(sehir)) q = q.Where(f => f.Sehir == sehir);
        if (alan is FaaliyetAlani fa) q = q.Where(f => f.FaaliyetAlani == fa);

        var vm = new FirmaHavuzuViewModel
        {
            Arama = arama, Sehir = sehir, Alan = alan,
            Sehirler = await db.Firmalar.Where(f => f.OnayDurumu == FirmaOnayDurumu.Uygun).Select(f => f.Sehir).Distinct().OrderBy(s => s).ToListAsync(),
            Firmalar = (await q
                .Select(f => new HavuzFirmasi(f.FirmaID, f.FirmaAdi, f.FaaliyetAlani, f.Sektor, f.Sehir, f.YurtDisiMi,
                    f.Basvurular.Count(b => IstatistikServisi.StajaBaslamis.Contains(b.Durum)),
                    f.Basvurular.Count(b => b.Durum == BasvuruDurumu.Basarili),
                    f.Ilanlar.Count(i => i.YayindaMi && i.SonBasvuruTarihi >= bugun)))
                .AsNoTracking().ToListAsync())
                .OrderByDescending(f => f.AktifIlanSayisi).ThenByDescending(f => f.StajyerSayisi).ThenBy(f => f.FirmaAdi)
                .ToList(),
            Ilanlar = await AktifIlanlar()
                .Where(i => (string.IsNullOrEmpty(sehir) || i.Firma.Sehir == sehir) && (alan == null || i.FaaliyetAlani == alan))
                .OrderBy(i => i.SonBasvuruTarihi).Take(20).ToListAsync(),
        };
        return View(vm);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var firma = await db.Firmalar.AsNoTracking().FirstOrDefaultAsync(f => f.FirmaID == id && f.OnayDurumu == FirmaOnayDurumu.Uygun);
        if (firma is null) return NotFound();

        var stajlar = await db.StajBasvurulari.Where(b => b.FirmaID == id && IstatistikServisi.StajaBaslamis.Contains(b.Durum))
            .Select(b => new { b.Durum, b.Departman }).ToListAsync();

        return View(new FirmaHavuzuDetayViewModel
        {
            Firma = firma,
            Ilanlar = await AktifIlanlar().Where(i => i.FirmaID == id).OrderBy(i => i.SonBasvuruTarihi).ToListAsync(),
            StajyerSayisi = stajlar.Count,
            BasariliSayisi = stajlar.Count(s => s.Durum == BasvuruDurumu.Basarili),
            Departmanlar = stajlar.Select(s => s.Departman).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(d => d).ToList(),
        });
    }

    private IQueryable<Models.Entities.StajIlani> AktifIlanlar()
    {
        var bugun = Bugun;
        return db.StajIlanlari.Include(i => i.Firma)
            .Where(i => i.YayindaMi && i.SonBasvuruTarihi >= bugun && i.Firma.OnayDurumu == FirmaOnayDurumu.Uygun)
            .AsNoTracking();
    }
}
