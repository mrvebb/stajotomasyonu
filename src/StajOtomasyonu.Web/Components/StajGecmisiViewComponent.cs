using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Components;

// Staj dosyasındaki "Bu staj dosyasının geçmişi" kartı. Yalnızca Komisyon ve Bölüm Başkanı görür.
public class StajGecmisiViewComponent(StajDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync(int basvuruId)
    {
        if (!(User.IsInRole(Roller.Komisyon) || User.IsInRole(Roller.BolumBaskani))) return Content("");
        return View(await IslemGecmisiSorgusu.StajinGecmisiAsync(db, basvuruId));
    }
}
