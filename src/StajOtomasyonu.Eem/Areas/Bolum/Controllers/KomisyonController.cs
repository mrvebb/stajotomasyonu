using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// Komisyon üyelerinin (hocaların) verdiği kararlar ve inceleme süreleri
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class KomisyonController(BolumRaporServisi rapor) : Controller
{
    public async Task<IActionResult> Index(string? yil) => View(await rapor.KomisyonRaporuAsync(yil));

    public async Task<IActionResult> Excel(string? yil) =>
        File(BolumRaporServisi.KomisyonExcel(await rapor.KomisyonRaporuAsync(yil)), ExcelTablosu.IcerikTipi, $"komisyon-kararlari-{DateTime.Now:yyyyMMdd}.xlsx");
}
