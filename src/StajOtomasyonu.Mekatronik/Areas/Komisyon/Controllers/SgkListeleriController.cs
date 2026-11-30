using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// KPTO'nun SGK işe girişini yaptığı öğrencileri Excel olarak gönderdiği listeler (indirme: /Dosya/SgkListesi/{id})
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class SgkListeleriController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index() =>
        View(await db.SgkListeleri
            .Include(l => l.GonderenKullanici)
            .Include(l => l.Basvurular).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(l => l.Basvurular).ThenInclude(b => b.Firma)
            .OrderByDescending(l => l.GonderimTarihi)
            .AsSplitQuery().AsNoTracking()
            .ToListAsync());
}
