using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

// Form 4 - Staj Değerlendirme Formu. Yönerge Madde 12 gereği gizlidir; öğrenci göremez,
// yalnızca staj komisyonu görür.
[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class DegerlendirmeController(StajDbContext db, AyarServisi ayarServisi, DosyaServisi dosyalar, BildirimServisi bildirim,
    EImzaServisi eImza, OnayKoduServisi onayKodu) : Controller
{
    private int SorumluID => User.ProfilID();

    public async Task<IActionResult> Index()
    {
        var stajlar = await db.StajBasvurulari
            .Where(b => b.SorumluID == SorumluID && (Durumlar.SorumluTakip.Contains(b.Durum) || Durumlar.Sonuclanmis.Contains(b.Durum)))
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici).Include(b => b.IsyeriDegerlendirmesi)
            .OrderBy(b => b.IsyeriDegerlendirmesi != null).ThenBy(b => b.BitisTarihi)
            .AsNoTracking()
            .ToListAsync();
        return View(stajlar);
    }

    public async Task<IActionResult> Form(int id)
    {
        var b = await StajGetirAsync(id);
        if (b is null) return NotFound();

        var d = b.IsyeriDegerlendirmesi;
        var vm = d is null
            ? new Form4ViewModel { BasvuruID = id, IseIlgiVeIstek = 0 }
            : new Form4ViewModel
            {
                BasvuruID = id, IseIlgiVeIstek = d.IseIlgiVeIstek, Sorumluluk = d.Sorumluluk, MeslekiBilgi = d.MeslekiBilgi,
                CalismaHizi = d.CalismaHizi, IletisimVeUyum = d.IletisimVeUyum, DevamDuzeni = d.DevamDuzeni, KurumKurallarinaUyum = d.KurumKurallarinaUyum, KisilerArasiUyum = d.KisilerArasiUyum, GelisimOnerisi = d.GelisimOnerisi,
                DevamYeterliMi = d.DevamYeterliMi, GenelSonuc = d.GenelSonuc, Gorus = d.Gorus
            };
        vm.Basvuru = b;
        vm.Duzenlenebilir = Duzenlenebilir(b);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> Form(int id, Form4ViewModel vm, string? kod)
    {
        var b = await StajGetirAsync(id);
        if (b is null) return NotFound();
        if (!Duzenlenebilir(b))
        {
            TempData["Hata"] = "Komisyon değerlendirmesi tamamlanan stajın formu değiştirilemez.";
            return RedirectToAction(nameof(Form), new { id });
        }

        // Form 4 de sorumlu koduyla onaylanarak gönderilir.
        // Kod, form hatasız olduğunda kullanılır ki hatalı formda boşa harcanmasın.
        OnayKodu? onay = null;
        if (ModelState.IsValid)
        {
            (var sonuc, onay) = await onayKodu.DogrulaAsync(User.KullaniciID(), kod);
            if (onay is null)
                ModelState.AddModelError("", OnayKoduServisi.HataMesaji(sonuc) + " Form kaydedilmedi.");
        }

        if (!ModelState.IsValid)
        {
            vm.Basvuru = b;
            vm.Duzenlenebilir = true;
            return View(vm);
        }

        var yeni = b.IsyeriDegerlendirmesi is null;
        var d = b.IsyeriDegerlendirmesi ?? new IsyeriDegerlendirmesi { BasvuruID = id, SorumluID = SorumluID };
        d.IseIlgiVeIstek = vm.IseIlgiVeIstek;
        d.Sorumluluk = vm.Sorumluluk;
        d.MeslekiBilgi = vm.MeslekiBilgi;
        d.CalismaHizi = vm.CalismaHizi;
        d.IletisimVeUyum = vm.IletisimVeUyum;
        d.DevamDuzeni = vm.DevamDuzeni;
        d.KurumKurallarinaUyum = vm.KurumKurallarinaUyum;
        d.KisilerArasiUyum = vm.KisilerArasiUyum;
        d.GelisimOnerisi = string.IsNullOrWhiteSpace(vm.GelisimOnerisi) ? null : vm.GelisimOnerisi.Trim();
        d.DevamYeterliMi = vm.DevamYeterliMi;
        d.GenelSonuc = vm.GenelSonuc;
        d.Gorus = string.IsNullOrWhiteSpace(vm.Gorus) ? null : vm.Gorus.Trim();
        d.DegerlendirmeTarihi = DateTime.Now;
        if (yeni)
        {
            db.IsyeriDegerlendirmeleri.Add(d);
            await bildirim.KomisyonaAsync("Form 4 dolduruldu",
                $"{b.Ogrenci.Kullanici.AdSoyad} – {b.StajAsamasi.GorunenAd()} için işyeri değerlendirme formu gönderildi.",
                $"/Komisyon/Degerlendirme/Detay/{id}");
        }
        await db.SaveChangesAsync();

        // Form içeriği imzalanır (her güncellemede yeni imza oluşturulur)
        var imza = eImza.Imzala(ImzaBelgeTuru.IsyeriDegerlendirmesi, d.DegerlendirmeID, SorumluID, User.KullaniciID(), EImzaServisi.Form4Ozeti(d),
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
        imza.OnayKoduID = onay!.OnayKoduID;
        db.ElektronikImzalar.Add(imza);
        d.Imza = imza;
        await db.SaveChangesAsync();

        TempData["Basari"] = $"Değerlendirme formu kaydedildi (onay kodu: {imza.KisaKod}). Form, öğrenciye gösterilmez; yalnızca staj komisyonu görür.";
        return RedirectToAction(nameof(Index));
    }

    // İsteğe bağlı: ıslak imzalı Form 3 / Form 4'ün taranmış hali
    [HttpPost]
    public async Task<IActionResult> EvrakYukle(int id, string kod, IFormFile? dosya)
    {
        var b = await StajGetirAsync(id);
        if (b is null) return NotFound();
        if (kod is not (EvrakKodlari.Form3 or EvrakKodlari.Form4)) return BadRequest();

        var tip = await db.EvrakTipleri.FirstAsync(t => t.Kod == kod);
        var (hata, kayit) = await dosyalar.KaydetAsync(dosya, $"basvurular/{id}", await ayarServisi.GetirAsync());
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Form), new { id });
        }

        foreach (var eski in await db.StajEvraklari.Where(e => e.BasvuruID == id && e.EvrakTipiID == tip.EvrakTipiID).ToListAsync())
        {
            dosyalar.Sil(eski.DosyaYolu);
            db.StajEvraklari.Remove(eski);
        }
        db.StajEvraklari.Add(new StajEvraki
        {
            BasvuruID = id, EvrakTipiID = tip.EvrakTipiID, DosyaAdi = kayit!.DosyaAdi, DosyaYolu = kayit.DosyaYolu,
            DosyaBoyutu = kayit.Boyut, IcerikTipi = kayit.IcerikTipi, YukleyenKullaniciID = User.KullaniciID()
        });
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{tip.Ad} yüklendi.";
        return RedirectToAction(nameof(Form), new { id });
    }

    private Task<StajBasvurusu?> StajGetirAsync(int id) =>
        db.StajBasvurulari.Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici).Include(b => b.Firma)
            .Include(b => b.IsyeriDegerlendirmesi).ThenInclude(d => d!.Imza).Include(b => b.DefterGunleri)
            .Include(b => b.Evraklar).ThenInclude(e => e.EvrakTipi)
            .FirstOrDefaultAsync(b => b.BasvuruID == id && b.SorumluID == SorumluID
                                      && (Durumlar.SorumluTakip.Contains(b.Durum) || Durumlar.Sonuclanmis.Contains(b.Durum)));

    // Form, staj başladıktan sonra ve komisyon sonucu açıklanana kadar doldurulabilir/güncellenebilir
    private static bool Duzenlenebilir(StajBasvurusu b) =>
        b.Durum is BasvuruDurumu.DevamEdiyor or BasvuruDurumu.RaporTeslimEdildi or BasvuruDurumu.Degerlendirmede or BasvuruDurumu.DuzeltmeIstendi;
}
