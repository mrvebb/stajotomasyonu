using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Infrastructure;

// Mezun öğrencinin hesabı salt okunurdur: geçmiş başvurularını, defterini, rapor çıktısını ve sonuçlarını görür;
// yeni başvuru, defter yazma, evrak yükleme, izin, itiraz gibi işlemleri yapamaz.
// Mezuniyet veritabanından okunur; komisyon öğrenciyi mezun işaretlediğinde öğrenci oturumu açıkken de geçerli olur.
public class MezunFiltresi(StajDbContext db) : IAsyncActionFilter
{
    // Görüntüleme değil, veri girişi formu açan sayfalar
    private static readonly HashSet<(string Controller, string Action)> FormSayfalari =
    [
        ("Basvuru", "Yeni"), ("Basvuru", "Duzenle"), ("Defter", "Gun"), ("FirmaHavuzu", "Basvur"),
    ];

    public const string Mesaj = "Mezun hesabınız yalnızca görüntüleme içindir: geçmiş staj bilgilerinize erişebilirsiniz, yeni işlem yapamazsınız.";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var user = context.HttpContext.User;
        var area = context.RouteData.Values["area"] as string;
        if (area != "Ogrenci" || user.Identity?.IsAuthenticated != true || user.Rol() != Rol.Ogrenci)
        {
            await next();
            return;
        }

        var controller = context.RouteData.Values["controller"] as string ?? "";
        var action = context.RouteData.Values["action"] as string ?? "";
        var islemMi = !HttpMethods.IsGet(context.HttpContext.Request.Method) || FormSayfalari.Contains((controller, action));
        if (islemMi)
        {
            var ogrenciId = user.ProfilID();
            if (await db.Ogrenciler.AnyAsync(o => o.OgrenciID == ogrenciId && o.MezunMu))
            {
                if (context.Controller is Controller c) c.TempData["Hata"] = Mesaj;
                context.Result = new RedirectToActionResult("Index", "Panel", new { area = "Ogrenci" });
                return;
            }
        }
        await next();
    }
}
