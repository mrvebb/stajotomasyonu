using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Controllers;

// Komisyonun ve bölüm başkanının rapor sayfaları: istatistikler ve mezuniyet kontrolü
[Authorize(Roles = $"{Roller.Komisyon},{Roller.BolumBaskani}")]
public class RaporlarController(IstatistikServisi istatistik) : Controller
{
    public async Task<IActionResult> Istatistik(string? yil) => View(await istatistik.IstatistikAsync(yil));

    public async Task<IActionResult> IstatistikExcel(string? yil) =>
        File(IstatistikServisi.IstatistikExcel(await istatistik.IstatistikAsync(yil)), ExcelTablosu.IcerikTipi, $"staj-istatistikleri-{DateTime.Now:yyyyMMdd}.xlsx");

    public async Task<IActionResult> Mezuniyet(string? arama, string? filtre, byte? sinif) =>
        View(await istatistik.MezuniyetAsync(arama, filtre, sinif));

    public async Task<IActionResult> MezuniyetExcel(string? arama, string? filtre, byte? sinif) =>
        File(IstatistikServisi.MezuniyetExcel(await istatistik.MezuniyetAsync(arama, filtre, sinif)), ExcelTablosu.IcerikTipi, $"mezuniyet-staj-kontrolu-{DateTime.Now:yyyyMMdd}.xlsx");
}
