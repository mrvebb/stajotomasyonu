using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Staj sonu değerlendirmesi (Bölüm Esasları Madde 8, Yönerge Madde 10)
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class DegerlendirmeController(StajDbContext db, BildirimServisi bildirim) : Controller
{
    public async Task<IActionResult> Index(string sekme = "bekleyen")
    {
        BasvuruDurumu[] durumlar = sekme switch
        {
            "duzeltme" => [BasvuruDurumu.DuzeltmeIstendi],
            "sonuclanan" => Durumlar.Sonuclanmis,
            _ => [BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede]
        };
        ViewBag.Sekme = sekme;
        ViewBag.Sayilar = await db.StajBasvurulari.Where(b => Durumlar.Degerlendirme.Contains(b.Durum) || Durumlar.Sonuclanmis.Contains(b.Durum))
            .GroupBy(b => b.Durum).ToDictionaryAsync(g => g.Key, g => g.Count());

        var liste = await db.StajBasvurulari.Where(b => durumlar.Contains(b.Durum))
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici).Include(b => b.Firma).Include(b => b.IsyeriDegerlendirmesi)
            .OrderBy(b => b.MulakatTarihi ?? DateTime.MaxValue).ThenBy(b => b.GuncellemeTarihi)
            .AsNoTracking()
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || !Durumlar.DefterliDurumlar.Contains(b.Durum)) return NotFound();

        var f4 = b.IsyeriDegerlendirmesi;
        // Yönerge 10-h: Form 4'te başarı durumu zayıf veya devamı yetersiz olan öğrenci başarısız sayılır
        var yalnizcaBasarisiz = f4 is not null && (f4.GenelSonuc == IsyeriSonucu.Basarisiz || !f4.DevamYeterliMi);

        return View(new DegerlendirmeDetayViewModel
        {
            Basvuru = b,
            FiiliGun = b.DefterGunleri.Count(g => g.DevamDurumu == DevamDurumu.Geldi),
            DevamsizGun = b.DefterGunleri.Count(g => g.DevamDurumu != DevamDurumu.Geldi),
            YalnizcaBasarisiz = yalnizcaBasarisiz,
            Form4Uyari = f4 is null
                ? "İş yeri sorumlusu Form 4'ü henüz doldurmadı. Form 4 olmadan yalnızca 'Başarısız' veya 'Düzeltme İste' kararı verilebilir."
                : yalnizcaBasarisiz ? "Form 4'te başarı durumu zayıf veya devam yetersiz; Yönerge 10-h gereği staj başarısız sayılır." : null
        });
    }

    // Bölüm Esasları 8-f: öğrenci belirtilen gün ve saatte mülakata alınır
    [HttpPost]
    public async Task<IActionResult> Mulakat(int id, DateTime? tarih, string? yer)
    {
        var b = await db.StajBasvurulari.FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null) return NotFound();
        if (b.Durum is not (BasvuruDurumu.RaporTeslimEdildi or BasvuruDurumu.Degerlendirmede))
            return RedirectToAction(nameof(Detay), new { id });
        if (tarih is null || tarih < DateTime.Now || string.IsNullOrWhiteSpace(yer))
        {
            TempData["Hata"] = "Mülakat için ileri bir tarih/saat ve yer giriniz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        b.MulakatTarihi = tarih;
        b.MulakatYeri = yer.Trim();
        b.Durum = BasvuruDurumu.Degerlendirmede;
        b.GuncellemeTarihi = DateTime.Now;
        await bildirim.OgrenciyeAsync(b.OgrenciID, "Mülakat tarihi belirlendi",
            $"{b.StajAsamasi.GorunenAd()} mülakatınız {tarih:dd.MM.yyyy HH:mm} tarihinde, {b.MulakatYeri}.", $"/Ogrenci/Basvuru/Detay/{id}");
        await db.SaveChangesAsync();

        TempData["Basari"] = "Mülakat planlandı ve öğrenciye bildirildi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    // Staj sonucu yalnızca Başarılı (geçti) veya Başarısız (kaldı) olabilir; rapor eksikse düzeltme istenir
    public async Task<IActionResult> Karar(int id, KararSonucu sonuc, string? gerekce, DateOnly? duzeltmeSonTarihi)
    {
        var b = await db.StajBasvurulari.Include(x => x.IsyeriDegerlendirmesi).Include(x => x.Kararlar)
            .FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null) return NotFound();
        if (b.Durum is not (BasvuruDurumu.RaporTeslimEdildi or BasvuruDurumu.Degerlendirmede))
        {
            TempData["Hata"] = "Bu staj için şu anda değerlendirme kararı verilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var hata = KararHatasi(b, sonuc, gerekce, duzeltmeSonTarihi);
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Detay), new { id });
        }

        var karar = new KomisyonKarari
        {
            UyeID = User.ProfilID(), KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = sonuc,
            Gerekce = string.IsNullOrWhiteSpace(gerekce) ? null : gerekce.Trim(), MulakatTarihi = b.MulakatTarihi
        };
        var link = $"/Ogrenci/Basvuru/Detay/{id}";

        if (sonuc == KararSonucu.DuzeltmeIstendi)
        {
            karar.DuzeltmeSonTarihi = duzeltmeSonTarihi;
            b.Durum = BasvuruDurumu.DuzeltmeIstendi;
            await bildirim.OgrenciyeAsync(b.OgrenciID, "Staj raporunuzda düzeltme istendi",
                $"{karar.Gerekce} Son tarih: {duzeltmeSonTarihi:dd.MM.yyyy}", link);
        }
        else
        {
            // Başarılı stajın tüm iş günleri kabul edilir, başarısız stajın hiçbiri
            var gun = sonuc == KararSonucu.Basarili ? b.ToplamIsGunu : 0;
            karar.KabulEdilenGun = gun;
            b.KabulEdilenGunSayisi = gun;
            b.SonucIlanTarihi = DateTime.Now;
            b.Durum = sonuc == KararSonucu.Basarili ? BasvuruDurumu.Basarili : BasvuruDurumu.Basarisiz;
            await bildirim.OgrenciyeAsync(b.OgrenciID, "Staj sonucunuz açıklandı",
                $"{b.StajAsamasi.GorunenAd()}: {b.Durum.GorunenAd()}.", "/Ogrenci/Sonuclar");
        }

        b.Kararlar.Add(karar);
        b.GuncellemeTarihi = DateTime.Now;
        await db.SaveChangesAsync();

        TempData["Basari"] = $"Değerlendirme kaydedildi: {sonuc.GorunenAd()}.";
        return RedirectToAction(nameof(Index));
    }

    private static string? KararHatasi(StajBasvurusu b, KararSonucu sonuc, string? gerekce, DateOnly? duzeltmeSon)
    {
        if (sonuc is not (KararSonucu.Basarili or KararSonucu.Basarisiz or KararSonucu.DuzeltmeIstendi))
            return "Geçersiz karar.";

        var f4 = b.IsyeriDegerlendirmesi;
        if (sonuc == KararSonucu.Basarili)
        {
            if (f4 is null)
                return "İş yeri değerlendirme formu (Form 4) doldurulmadan staj başarılı sayılamaz.";
            if (f4.GenelSonuc == IsyeriSonucu.Basarisiz || !f4.DevamYeterliMi)
                return "Form 4'te başarı durumu zayıf veya devam durumu yetersiz olan öğrenci başarısız sayılır (Yönerge Madde 10-h).";
        }

        if (sonuc != KararSonucu.Basarili && string.IsNullOrWhiteSpace(gerekce))
            return "Bu karar için öğrenciye iletilecek gerekçe zorunludur.";

        if (sonuc == KararSonucu.DuzeltmeIstendi && (duzeltmeSon is null || duzeltmeSon <= DateOnly.FromDateTime(DateTime.Today)))
            return "Rapor düzeltmesi için ileri bir son tarih belirleyiniz (Yönerge Madde 10-e).";

        return null;
    }
}
