using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;

namespace StajOtomasyonu.Web.Components;

// Anasayfada ve panellerde kullanılan "Genel Duyurular" kartı
public class DuyurularViewComponent(StajDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int adet = 5)
    {
        var duyurular = await db.Duyurular
            .Where(d => d.YayindaMi)
            .OrderByDescending(d => d.YayinTarihi)
            .Take(adet)
            .AsNoTracking()
            .ToListAsync();
        return View(duyurular);
    }
}
