using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Komisyonun öğrencilerin staj durumlarını yıllara göre takip ettiği ekran
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class TakipController(StajDbContext db, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index(TakipFiltre filtre)
    {
        var ayar = await ayarServisi.GetirAsync();
        return View(await TakipSorgusu.HazirlaAsync(db, filtre, ayar.ToplamGerekenGun));
    }

    public async Task<IActionResult> Excel(TakipFiltre filtre)
    {
        var vm = await TakipSorgusu.HazirlaAsync(db, filtre, 0);
        return File(TakipSorgusu.Excel(vm.Basvurular), ExcelTablosu.IcerikTipi, $"staj-takip-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    // Başarılı bulunan stajların listesi (seçili yıl/dönem/aşama için) Excel'de açılacak dosya olarak kaydedilir
    public async Task<IActionResult> BasariliExcel(TakipFiltre filtre)
    {
        var stajlar = await TakipSorgusu.BasarililarAsync(db, filtre);
        var ek = string.IsNullOrWhiteSpace(filtre.Yil) ? "" : $"-{filtre.Yil}";
        return File(TakipSorgusu.BasariliExcel(stajlar), ExcelTablosu.IcerikTipi, $"basarili-stajlar{ek}-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }
}
