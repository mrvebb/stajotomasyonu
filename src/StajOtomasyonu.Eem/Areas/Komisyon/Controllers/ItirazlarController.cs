using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Yönerge 10-k: itiraz, intikalinden itibaren bir hafta içinde yazılı ve gerekçeli sonuçlandırılır
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class ItirazlarController(StajDbContext db, BildirimServisi bildirim) : Controller
{
    public async Task<IActionResult> Index()
    {
        var itirazlar = await db.Itirazlar
            .Include(i => i.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(i => i.Basvuru).ThenInclude(b => b.Firma)
            .Include(i => i.Basvuru).ThenInclude(b => b.Kararlar)
            .Include(i => i.SonuclandiranUye).ThenInclude(u => u!.Kullanici)
            .OrderBy(i => i.Durum).ThenByDescending(i => i.ItirazTarihi)
            .AsSplitQuery().AsNoTracking()
            .ToListAsync();
        return View(itirazlar);
    }

    [HttpPost]
    public async Task<IActionResult> Karar(int itirazId, bool kabul, string? aciklama)
    {
        var itiraz = await db.Itirazlar.Include(i => i.Basvuru).ThenInclude(b => b.Kararlar)
            .FirstOrDefaultAsync(i => i.ItirazID == itirazId);
        if (itiraz is null) return NotFound();
        if (itiraz.Durum != ItirazDurumu.Bekliyor)
        {
            TempData["Hata"] = "Bu itiraz zaten sonuçlandırılmış.";
            return RedirectToAction(nameof(Index));
        }
        if (string.IsNullOrWhiteSpace(aciklama))
        {
            TempData["Hata"] = "İtiraz sonucu yazılı ve gerekçeli olmalıdır; açıklama giriniz.";
            return RedirectToAction(nameof(Index));
        }

        var b = itiraz.Basvuru;
        if (kabul)
        {
            // Yalnızca başarısız sonuca itiraz edilir; kabul edilen itirazda staj başarılı sayılır ve tüm günleri kabul edilir
            b.KabulEdilenGunSayisi = b.ToplamIsGunu;
            b.Durum = BasvuruDurumu.Basarili;
            b.SonucIlanTarihi = DateTime.Now;
        }

        itiraz.Durum = kabul ? ItirazDurumu.KabulEdildi : ItirazDurumu.Reddedildi;
        itiraz.SonucAciklama = aciklama.Trim();
        itiraz.SonuclandiranUyeID = User.ProfilID();
        itiraz.SonucTarihi = DateTime.Now;

        b.Kararlar.Add(new KomisyonKarari
        {
            UyeID = User.ProfilID(), KararAsamasi = KararAsamasi.ItirazSonucu,
            Sonuc = kabul ? KararSonucu.ItirazKabul : KararSonucu.ItirazRed,
            KabulEdilenGun = kabul ? b.KabulEdilenGunSayisi : null, Gerekce = itiraz.SonucAciklama
        });
        b.GuncellemeTarihi = DateTime.Now;

        await bildirim.OgrenciyeAsync(b.OgrenciID, kabul ? "İtirazınız kabul edildi" : "İtirazınız reddedildi",
            kabul ? $"Yeni sonuç: {b.Durum.GorunenAd()}. {itiraz.SonucAciklama}" : itiraz.SonucAciklama,
            "/Ogrenci/Sonuclar");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"İtiraz {(kabul ? "kabul edildi" : "reddedildi")} ve öğrenciye bildirildi.";
        return RedirectToAction(nameof(Index));
    }
}
