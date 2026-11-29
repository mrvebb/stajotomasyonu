using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;

namespace StajOtomasyonu.Web.Components;

// Header'daki zil ikonu ve okunmamış bildirim sayısı
public class BildirimZiliViewComponent(StajDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var id = UserClaimsPrincipal.KullaniciID();
        var sayi = await db.Bildirimler.CountAsync(b => b.KullaniciID == id && !b.OkunduMu);
        return View(sayi);
    }
}
