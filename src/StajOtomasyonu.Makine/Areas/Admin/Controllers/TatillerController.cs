using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// İş günü hesabında düşülen resmi tatiller (dini bayramlar her yıl buradan eklenir).
// Resmi tatil izinli gün sayılır; staj yapılmaz.
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class TatillerController(StajDbContext db, AyarServisi ayarServisi, DosyaServisi dosyalar, BildirimServisi bildirim) : Controller
{
    public async Task<IActionResult> Index(int? yil)
    {
        var yillar = await db.ResmiTatiller.Select(t => t.Tarih.Year).Distinct().OrderBy(y => y).ToListAsync();
        var secili = yil ?? (yillar.Contains(DateTime.Today.Year) ? DateTime.Today.Year : yillar.LastOrDefault(DateTime.Today.Year));
        ViewBag.Yillar = yillar.Union([secili, DateTime.Today.Year + 1]).Distinct().Order().ToList();
        ViewBag.Yil = secili;
        return View(await db.ResmiTatiller.Where(t => t.Tarih.Year == secili).OrderBy(t => t.Tarih).AsNoTracking().ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Ekle(DateOnly? tarih, string? aciklama)
    {
        if (tarih is null || string.IsNullOrWhiteSpace(aciklama))
            TempData["Hata"] = "Tarih ve açıklama zorunludur.";
        else if (await db.ResmiTatiller.AnyAsync(t => t.Tarih == tarih))
            TempData["Hata"] = $"{tarih:dd.MM.yyyy} zaten tatil olarak kayıtlı.";
        else
        {
            var ad = aciklama.Trim()[..Math.Min(100, aciklama.Trim().Length)];
            var uzayan = await TatilIzniUygulaAsync(tarih.Value, ad);
            db.ResmiTatiller.Add(new ResmiTatil { Tarih = tarih.Value, Aciklama = ad });
            await db.SaveChangesAsync();
            TempData["Basari"] = $"{tarih:dd.MM.yyyy} resmi tatil olarak eklendi."
                + (uzayan > 0 ? $" Bu güne denk gelen {uzayan} stajda gün izinli sayıldı ve staj bitişi 1 iş günü uzatıldı; öğrenciler, sorumlular ve gerekiyorsa KPTO bilgilendirildi." : "");
        }
        return RedirectToAction(nameof(Index), new { yil = tarih?.Year });
    }

    // Resmi tatil izinli gün sayılır: o gün staj yapılmaz. Tarihi bu güne denk gelen stajlar bir iş günü uzar
    // (yapılması gereken gün sayısı değişmez) ve o güne ait onaylanmamış defter kaydı kaldırılır.
    private async Task<int> TatilIzniUygulaAsync(DateOnly tarih, string ad)
    {
        var eskiTatiller = await ayarServisi.TatillerAsync();
        var yeniTatiller = new HashSet<DateOnly>(eskiTatiller) { tarih };
        var durumlar = IzinKurallari.TatilUzatilacakDurumlar;
        var stajlar = await db.StajBasvurulari.Include(b => b.Firma).Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.DefterGunleri)
            .Where(b => durumlar.Contains(b.Durum) && b.BaslangicTarihi <= tarih && b.BitisTarihi >= tarih)
            .ToListAsync();

        var adet = 0;
        foreach (var b in stajlar)
        {
            if (IzinKurallari.TatilUzatmasi(b, tarih, eskiTatiller, yeniTatiller) is not DateOnly yeniBitis) continue;
            var eskiBitis = b.BitisTarihi;
            b.BitisTarihi = yeniBitis;
            b.GuncellemeTarihi = DateTime.Now;
            b.Izinler.Add(new StajIzni
            {
                Tur = IzinTuru.ResmiTatil, BaslangicTarihi = tarih, GunSayisi = 1, Aciklama = ad,
                EskiBitisTarihi = eskiBitis, YeniBitisTarihi = yeniBitis, KaydedenKullaniciID = User.KullaniciID()
            });
            foreach (var g in b.DefterGunleri.Where(g => g.Tarih == tarih && g.SorumluOnayi != GunOnayDurumu.Onaylandi).ToList())
            {
                if (g.SayfaDosyaYolu is not null) dosyalar.Sil(g.SayfaDosyaYolu);
                db.StajDefteriGunleri.Remove(g);
            }

            // Uzayan staj, öğrencinin sonraki stajıyla (ör. arka arkaya Staj 2) çakışabilir
            var cakisan = await db.StajBasvurulari
                .Where(x => x.OgrenciID == b.OgrenciID && x.BasvuruID != b.BasvuruID && !Durumlar.Pasif.Contains(x.Durum)
                            && x.BaslangicTarihi > eskiBitis && x.BaslangicTarihi <= yeniBitis)
                .Select(x => new { x.StajAsamasi, x.BaslangicTarihi }).FirstOrDefaultAsync();
            var mesaj = $"{tarih:dd.MM.yyyy} ({ad}) resmi tatil olarak eklendi; bu gün staj yapılmaz ve izinli sayılır. "
                        + $"{b.StajAsamasi.GorunenAd()} – {b.Firma.FirmaAdi} stajının bitişi {eskiBitis:dd.MM.yyyy} → {yeniBitis:dd.MM.yyyy}."
                        + (cakisan is null ? "" : $" Uyarı: {cakisan.StajAsamasi.GorunenAd()} {cakisan.BaslangicTarihi:dd.MM.yyyy} tarihinde başlıyor ve uzayan stajla çakışıyor; başlangıcı ertelenmelidir.");
            if (cakisan is not null)
                await bildirim.KomisyonaAsync("Resmi tatil nedeniyle staj çakışması", $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) – " + mesaj, $"/Komisyon/Basvurular/Detay/{b.BasvuruID}");
            await bildirim.OgrenciyeAsync(b.OgrenciID, "Resmi tatil: staj bitişiniz uzadı", mesaj, $"/Ogrenci/Basvuru/Detay/{b.BasvuruID}");
            if (b.Durum is BasvuruDurumu.KomisyonOnayladi or BasvuruDurumu.DevamEdiyor)
                await bildirim.SorumluyaAsync(b.SorumluID, "Resmi tatil: stajyerin bitişi uzadı", $"{b.Ogrenci.Kullanici.AdSoyad} – " + mesaj, "/Sorumlu/Stajyerler");
            if (b.SgkGirisTarihi is not null && b.SgkCikisTarihi is null)
                await bildirim.RoleAsync(Rol.Kpto, "Staj bitişi değişti (resmi tatil)",
                    $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) – " + mesaj + " SGK işten ayrılış yeni bitiş tarihine göre yapılmalıdır.", "/Kpto/Panel?sekme=cikis");
            adet++;
        }
        return adet;
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var t = await db.ResmiTatiller.FindAsync(id);
        if (t is null) return NotFound();
        db.ResmiTatiller.Remove(t);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{t.Tarih:dd.MM.yyyy} tatil listesinden çıkarıldı. Bu tatil nedeniyle uzatılmış stajların bitiş tarihi otomatik kısaltılmaz.";
        return RedirectToAction(nameof(Index), new { yil = t.Tarih.Year });
    }
}
