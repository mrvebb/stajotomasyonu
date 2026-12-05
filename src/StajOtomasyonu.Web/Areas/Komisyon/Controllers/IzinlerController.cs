using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KomisyonPaneli.Controllers;

// Öğrencinin hastalık / mazeret izni talepleri. Talep önce komisyona düşer; komisyon izin sebebini geçerli bulursa
// izinli iş günleri stajın sonuna eklenir, günler defterde izinli/raporlu işaretlenir, iş yeri sorumlusuna ve
// sigorta bitişi değiştiği için KPTO'ya iletilir. Reddedilen talep stajı etkilemez; öğrenciye gerekçesiyle bildirilir.
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class IzinlerController(StajDbContext db, BildirimServisi bildirim, AyarServisi ayarServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var izinler = await db.StajIzinleri
            .Include(i => i.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(i => i.Basvuru).ThenInclude(b => b.Firma)
            .Include(i => i.Basvuru).ThenInclude(b => b.Evraklar).ThenInclude(e => e.EvrakTipi)
            .Include(i => i.KararVerenKullanici)
            .Where(i => i.Tur != IzinTuru.ResmiTatil)
            .OrderBy(i => i.Durum == IzinDurumu.Bekliyor ? 0 : 1)
            .ThenByDescending(i => i.KararTarihi ?? i.KayitTarihi)
            .Take(200)
            .AsSplitQuery().AsNoTracking()
            .ToListAsync();
        return View(izinler);
    }

    [HttpPost]
    public async Task<IActionResult> Karar(int izinId, bool onay, string? not)
    {
        var izin = await db.StajIzinleri.FirstOrDefaultAsync(i => i.IzinID == izinId);
        if (izin is null) return NotFound();
        if (izin.Durum != IzinDurumu.Bekliyor)
        {
            TempData["Hata"] = "Bu izin talebi zaten sonuçlandırılmış.";
            return RedirectToAction(nameof(Index));
        }
        if (!onay && string.IsNullOrWhiteSpace(not))
        {
            TempData["Hata"] = "Reddetme gerekçesini yazınız; öğrenciye bildirilecek.";
            return RedirectToAction(nameof(Index));
        }

        var b = await db.StajBasvurulari
            .Include(x => x.Firma).Include(x => x.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(x => x.Izinler).Include(x => x.DefterGunleri)
            .AsSplitQuery()
            .FirstAsync(x => x.BasvuruID == izin.BasvuruID);
        izin = b.Izinler.First(i => i.IzinID == izinId);
        var kimlik = $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) – {b.StajAsamasi.GorunenAd()}, {b.Firma.FirmaAdi}";
        var izinMetni = $"{izin.Tur.GorunenAd()}, {izin.BaslangicTarihi:dd.MM.yyyy} itibarıyla {izin.GunSayisi} iş günü";

        izin.KararVerenKullaniciID = User.KullaniciID();
        izin.KararTarihi = DateTime.Now;
        izin.KararNotu = string.IsNullOrWhiteSpace(not) ? null : not.Trim()[..Math.Min(500, not.Trim().Length)];

        if (!onay)
        {
            izin.Durum = IzinDurumu.Reddedildi;
            await bildirim.OgrenciyeAsync(b.OgrenciID, "İzin talebiniz reddedildi",
                $"{izinMetni} izin talebiniz komisyonca uygun bulunmadı; staj bitiş tarihiniz değişmedi. Gerekçe: {izin.KararNotu}",
                $"/Ogrenci/Basvuru/Detay/{b.BasvuruID}");
            await db.SaveChangesAsync();
            TempData["Basari"] = "İzin talebi reddedildi ve öğrenciye bildirildi.";
            return RedirectToAction(nameof(Index));
        }

        // Talepten bu yana staj veya defter değişmiş olabilir: kurallar onay anında yeniden denetlenir
        var tatiller = await ayarServisi.TatillerAsync();
        if (IzinKurallari.Hata(b, izin.BaslangicTarihi, izin.GunSayisi, izin.Aciklama, tatiller, haric: izin) is { } hata)
        {
            TempData["Hata"] = $"İzin onaylanamadı: {hata} Talebi gerekçesiyle reddedebilirsiniz.";
            return RedirectToAction(nameof(Index));
        }

        var eskiBitis = b.BitisTarihi;
        var yeniBitis = IzinKurallari.YeniBitisTarihi(b, izin.GunSayisi, tatiller);
        var izinGunleri = IzinKurallari.IzinGunleri(izin.BaslangicTarihi, izin.GunSayisi, b.CumartesiDahilMi, tatiller);

        izin.Durum = IzinDurumu.Onaylandi;
        izin.EskiBitisTarihi = eskiBitis;
        izin.YeniBitisTarihi = yeniBitis;
        b.BitisTarihi = yeniBitis;
        b.IzinGunSayisi += izin.GunSayisi;
        b.GuncellemeTarihi = DateTime.Now;

        // İzinli günler defterde "raporlu/izinli" olarak işaretlenir (sorumlunun onayına düşer)
        var tumGunler = IsGunuHesaplayici.IsGunleri(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller).ToList();
        var devam = izin.Tur == IzinTuru.Hastalik ? DevamDurumu.Raporlu : DevamDurumu.Izinli;
        foreach (var tarih in izinGunleri)
        {
            var g = b.DefterGunleri.FirstOrDefault(x => x.Tarih == tarih);
            if (g is null)
                b.DefterGunleri.Add(g = new StajDefteriGunu { Tarih = tarih, GunNo = tumGunler.IndexOf(tarih) + 1, CalismaKonusu = izin.Tur.GorunenAd(), Icerik = izin.Aciklama });
            else if (g.SorumluOnayi == GunOnayDurumu.Onaylandi && g.DevamDurumu == devam)
                continue;
            else
                g.GuncellemeTarihi = DateTime.Now;
            g.DevamDurumu = devam;
            g.SorumluOnayi = GunOnayDurumu.Bekliyor;
            g.OnayTarihi = null;
        }

        // Uzayan staj, öğrencinin sonraki stajıyla (ör. arka arkaya Staj 2) çakışabilir: onay engellenmez, uyarı verilir
        var cakisan = await db.StajBasvurulari
            .Where(x => x.OgrenciID == b.OgrenciID && x.BasvuruID != b.BasvuruID && !Durumlar.Pasif.Contains(x.Durum)
                        && x.BaslangicTarihi > eskiBitis && x.BaslangicTarihi <= yeniBitis)
            .Select(x => new { x.StajAsamasi, x.BaslangicTarihi }).FirstOrDefaultAsync();
        var cakismaUyarisi = cakisan is null ? "" :
            $" Uyarı: {cakisan.StajAsamasi.GorunenAd()} {cakisan.BaslangicTarihi:dd.MM.yyyy} tarihinde başlıyor ve uzayan stajla çakışıyor; {cakisan.StajAsamasi.GorunenAd()} başlangıcı ertelenmelidir.";

        var mesaj = $"{kimlik}: {izinMetni}. Staj bitişi {eskiBitis:dd.MM.yyyy} → {yeniBitis:dd.MM.yyyy}." + cakismaUyarisi;
        await bildirim.OgrenciyeAsync(b.OgrenciID, "İzin talebiniz onaylandı",
            $"{izinMetni} izniniz komisyonca onaylandı. Stajınız {yeniBitis:dd.MM.yyyy} tarihinde bitecek." + cakismaUyarisi,
            $"/Ogrenci/Basvuru/Detay/{b.BasvuruID}");
        await bildirim.SorumluyaAsync(b.SorumluID, "Stajyerinizin izni onaylandı", mesaj + " İzinli günleri defterde onaylayınız.", "/Sorumlu/Defter");
        await bildirim.RoleAsync(Rol.Kpto, "Staj bitişi değişti (komisyon onaylı izin)",
            mesaj + " SGK işten ayrılış yeni bitiş tarihine göre yapılmalıdır.", "/Kpto/Panel?sekme=cikis");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"İzin onaylandı: staj bitişi {yeniBitis:dd.MM.yyyy} oldu. Öğrenci, iş yeri sorumlusu ve KPTO bilgilendirildi.";
        if (cakisan is not null) TempData["Hata"] = cakismaUyarisi.Trim();
        return RedirectToAction(nameof(Index));
    }
}
