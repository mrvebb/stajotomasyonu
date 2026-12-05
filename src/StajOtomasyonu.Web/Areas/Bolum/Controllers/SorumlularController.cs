using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.BolumPaneli.Controllers;

// İş yeri sorumlularının defter onayları, Form 4 puanları ve stajyerlerinin başarısı
[Area("Bolum")]
[Authorize(Roles = Roller.BolumBaskani)]
public class SorumlularController(BolumRaporServisi rapor) : Controller
{
    public async Task<IActionResult> Index(string? yil, string? arama) => View(await rapor.SorumluRaporuAsync(yil, arama));

    public async Task<IActionResult> Excel(string? yil, string? arama) =>
        File(BolumRaporServisi.SorumluExcel(await rapor.SorumluRaporuAsync(yil, arama)), ExcelTablosu.IcerikTipi, $"isyeri-sorumlulari-{DateTime.Now:yyyyMMdd}.xlsx");
}
