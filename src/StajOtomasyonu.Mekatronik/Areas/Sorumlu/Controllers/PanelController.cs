using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class PanelController(StajDbContext db) : Controller
{
    // Sorumlunun ilgilendiği (komisyon onayı sonrası) staj durumları
    private static readonly BasvuruDurumu[] TakipDurumlari =
    [
        BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor, BasvuruDurumu.RaporTeslimEdildi,
        BasvuruDurumu.Degerlendirmede, BasvuruDurumu.DuzeltmeIstendi
    ];

    public async Task<IActionResult> Index()
    {
        var sorumluId = User.ProfilID();
        var firmaAdi = await db.IsyeriSorumlulari.Where(s => s.SorumluID == sorumluId)
            .Select(s => s.Firma.FirmaAdi).FirstAsync();

        var stajyerler = await db.StajBasvurulari
            .Where(b => b.SorumluID == sorumluId && TakipDurumlari.Contains(b.Durum))
            .OrderBy(b => b.BaslangicTarihi)
            .Select(b => new StajyerSatiri(
                b.BasvuruID,
                b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad,
                b.Departman,
                b.StajAsamasi,
                b.Durum,
                b.BaslangicTarihi,
                b.BitisTarihi,
                b.DefterGunleri.Count,
                b.DefterGunleri.Count(g => g.SorumluOnayi == GunOnayDurumu.Bekliyor),
                b.ToplamIsGunu + b.IzinGunSayisi))
            .ToListAsync();

        var vm = new SorumluPanelViewModel
        {
            FirmaAdi = firmaAdi,
            Stajyerler = stajyerler,
            AktifStajyer = stajyerler.Count(s => s.Durum == BasvuruDurumu.DevamEdiyor),
            OnayBekleyenGun = stajyerler.Sum(s => s.OnayBekleyenGun),
            // Staj bitmiş ama Form 4 doldurulmamış stajyerler
            Form4Bekleyen = await db.StajBasvurulari.CountAsync(b =>
                b.SorumluID == sorumluId && TakipDurumlari.Contains(b.Durum)
                && b.BitisTarihi <= DateOnly.FromDateTime(DateTime.Today) && b.IsyeriDegerlendirmesi == null)
        };
        return View(vm);
    }
}
