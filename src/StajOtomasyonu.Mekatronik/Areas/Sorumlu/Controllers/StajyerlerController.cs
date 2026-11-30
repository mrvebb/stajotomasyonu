using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class StajyerlerController(StajDbContext db) : Controller
{
    private int SorumluID => User.ProfilID();

    public async Task<IActionResult> Index()
    {
        var stajlar = await db.StajBasvurulari
            .Where(b => b.SorumluID == SorumluID && b.Durum != BasvuruDurumu.Taslak && b.Durum != BasvuruDurumu.Gonderildi
                        && b.Durum != BasvuruDurumu.EvrakEksik && b.Durum != BasvuruDurumu.Reddedildi)
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.DefterGunleri).Include(b => b.IsyeriDegerlendirmesi)
            .OrderByDescending(b => b.BaslangicTarihi)
            .AsNoTracking()
            .ToListAsync();
        return View(stajlar);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || b.SorumluID != SorumluID) return NotFound();
        return View(b);
    }
}
