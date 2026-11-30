using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.OgrenciPaneli.Controllers;

[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class PanelController(StajDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var ogrenciId = User.ProfilID();
        var ogrenci = await db.Ogrenciler.Include(o => o.Kullanici).FirstAsync(o => o.OgrenciID == ogrenciId);

        var basvurular = await db.StajBasvurulari
            .Where(b => b.OgrenciID == ogrenciId)
            .Include(b => b.Firma)
            .Include(b => b.Donem)
            .Include(b => b.DefterGunleri)
            .OrderBy(b => b.StajAsamasi).ThenByDescending(b => b.OlusturmaTarihi)
            .AsNoTracking()
            .ToListAsync();

        var ayarlar = await db.SistemAyarlari.ToDictionaryAsync(a => a.Anahtar, a => a.Deger);

        var vm = new OgrenciPanelViewModel
        {
            Ogrenci = ogrenci,
            Basvurular = basvurular,
            GerekenToplamGun = int.Parse(ayarlar["Staj1GunSayisi"]) + int.Parse(ayarlar["Staj2GunSayisi"]),
            KabulEdilenToplamGun = basvurular.Sum(b => b.KabulEdilenGunSayisi ?? 0),
            MinYariyil = int.Parse(ayarlar["MinTamamlananYariyil"])
        };
        return View(vm);
    }
}
