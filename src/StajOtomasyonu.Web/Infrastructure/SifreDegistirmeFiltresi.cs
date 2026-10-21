using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace StajOtomasyonu.Web.Infrastructure;

// Komisyonun sıfırladığı (geçici) şifreyle giriş yapan kullanıcı,
// şifresini değiştirene kadar yalnızca Hesap sayfalarına erişebilir.
public class SifreDegistirmeFiltresi : IActionFilter
{
    public void OnActionExecuting(ActionExecutingContext context)
    {
        var kullanici = context.HttpContext.User;
        if (kullanici.Identity?.IsAuthenticated != true || !kullanici.HasClaim(OzelClaimler.SifreDegistirmeli, "true"))
            return;

        var controller = context.RouteData.Values["controller"] as string;
        if (controller is "Hesap" or "Home")
            return;

        context.Result = new RedirectToActionResult("Profil", "Hesap", new { area = "" });
    }

    public void OnActionExecuted(ActionExecutedContext context) { }
}
