using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

// Defter onayı ve Form 4 ekranlarındaki "E-postama doğrulama kodu gönder" düğmesi.
// Sayfa yenilenmeden çağrılır ki doldurulmakta olan form kaybolmasın.
[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class OnayKoduController(OnayKoduServisi onayKodu) : Controller
{
    [HttpPost]
    public async Task<IActionResult> Gonder()
    {
        var s = await onayKodu.GonderAsync(User.KullaniciID(), HttpContext.Connection.RemoteIpAddress?.ToString());
        return Json(new { basarili = s.Basarili, mesaj = s.Mesaj, demoKod = s.DemoKod });
    }
}
