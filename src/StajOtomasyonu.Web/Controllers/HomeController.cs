using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Models;

namespace StajOtomasyonu.Web.Controllers;

public class HomeController : Controller
{
    // Bilgisayar Mühendisliği staj anasayfası. Sitenin girişi ("/") Teknoloji Fakültesi sayfasıdır (FakulteController).
    [Route("bilgisayar")]
    public IActionResult Index() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    // 404 gibi gövdesiz hata yanıtlarında boş sayfa yerine gösterilir (Program.cs → UseStatusCodePagesWithReExecute)
    // Hata POST isteğinde oluştuysa sayfa da POST ile yeniden çalıştırılır; CSRF kontrolü burada atlanır
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [IgnoreAntiforgeryToken]
    public IActionResult Durum(int kod)
    {
        Response.StatusCode = kod;
        return View(kod);
    }
}
