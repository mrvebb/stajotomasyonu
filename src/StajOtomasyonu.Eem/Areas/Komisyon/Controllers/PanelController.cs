using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class PanelController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var vm = new KomisyonPanelViewModel
        {
            BekleyenBasvuru = await db.StajBasvurulari.CountAsync(b => b.Durum == BasvuruDurumu.Gonderildi),
            OnayBekleyenFirma = await db.Firmalar.CountAsync(f => f.OnayDurumu == FirmaOnayDurumu.Beklemede),
            DegerlendirmeBekleyen = await db.StajBasvurulari.CountAsync(b => SorguUzantilari.DegerlendirmeDurumlari.Contains(b.Durum)),
            BekleyenItiraz = await db.Itirazlar.CountAsync(i => i.Durum == ItirazDurumu.Bekliyor),
            BekleyenIzin = await db.StajIzinleri.CountAsync(i => i.Durum == IzinDurumu.Bekliyor),
            BekleyenBasvurular = await db.StajBasvurulari
                .Where(b => b.Durum == BasvuruDurumu.Gonderildi || SorguUzantilari.DegerlendirmeDurumlari.Contains(b.Durum))
                .OrderBy(b => b.GonderimTarihi)
                .SatiraDonustur()
                .ToListAsync()
        };
        return View(vm);
    }
}
