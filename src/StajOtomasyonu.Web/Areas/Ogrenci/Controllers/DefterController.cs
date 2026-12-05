using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.OgrenciPaneli.Controllers;

// Öğrenci staj defterini gün gün bu ekrandan doldurur (Bölüm Esasları 6-d: günü gününe raporlanır)
[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class DefterController(StajDbContext db, AyarServisi ayarServisi, DosyaServisi dosyalar) : Controller
{
    private int OgrenciID => User.ProfilID();
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> Index(int? basvuruId)
    {
        var stajlar = await db.StajBasvurulari
            .Where(b => b.OgrenciID == OgrenciID && Durumlar.DefterliDurumlar.Contains(b.Durum))
            .Include(b => b.Firma).Include(b => b.DefterGunleri).ThenInclude(g => g.Imza)
            .Include(b => b.Sorumlu).ThenInclude(s => s!.Kullanici)
            .OrderByDescending(b => b.BaslangicTarihi)
            .AsNoTracking()
            .ToListAsync();

        if (stajlar.Count == 0)
            return View("Bos");

        // Seçili değilse devam eden staj, yoksa en son staj açılır
        var basvuru = stajlar.FirstOrDefault(b => b.BasvuruID == basvuruId)
                      ?? stajlar.FirstOrDefault(b => b.Durum == BasvuruDurumu.DevamEdiyor)
                      ?? stajlar[0];

        var tatiller = await ayarServisi.TatillerAsync();
        var gunler = IsGunuHesaplayici.IsGunleri(basvuru.BaslangicTarihi, basvuru.BitisTarihi, basvuru.CumartesiDahilMi, tatiller)
            .Select((t, i) => new DefterGunuSatiri
            {
                GunNo = i + 1, Tarih = t, Gelecek = t > Bugun,
                Kayit = basvuru.DefterGunleri.FirstOrDefault(g => g.Tarih == t)
            }).ToList();

        // Pazar ve (çalışılmıyorsa) Cumartesiye denk gelmeyen resmi tatiller listede "izinli" olarak gösterilir
        var aralikTatilleri = await db.ResmiTatiller
            .Where(t => t.Tarih >= basvuru.BaslangicTarihi && t.Tarih <= basvuru.BitisTarihi).OrderBy(t => t.Tarih).AsNoTracking().ToListAsync();
        var tatilSatirlari = aralikTatilleri
            .Where(t => IsGunuHesaplayici.IsGunuMu(t.Tarih, basvuru.CumartesiDahilMi, new HashSet<DateOnly>())).ToList();

        return View(new DefterViewModel
        {
            Basvuru = basvuru,
            DigerStajlar = stajlar,
            Gunler = gunler,
            Tatiller = tatilSatirlari,
            Duzenlenebilir = basvuru.Durum == BasvuruDurumu.DevamEdiyor,
            SablonBelgeID = await RaporSayfasiSablonuAsync()
        });
    }

    public async Task<IActionResult> Gun(int basvuruId, DateOnly tarih)
    {
        var (b, gunNo, hata) = await GunKontrolAsync(basvuruId, tarih);
        if (b is null) return NotFound();
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index), new { basvuruId });
        }

        var kayit = await db.StajDefteriGunleri.Include(g => g.Ekler).Include(g => g.Imza).ThenInclude(i => i!.Sorumlu).ThenInclude(s => s.Kullanici)
            .AsNoTracking().FirstOrDefaultAsync(g => g.BasvuruID == basvuruId && g.Tarih == tarih);
        var ayar = await ayarServisi.GetirAsync();
        return View(new DefterGunuFormViewModel
        {
            BasvuruID = basvuruId, Tarih = tarih, GunNo = gunNo, Kayit = kayit, MinKarakter = ayar.DefterMinKarakter,
            FirmaAdi = b.Firma.FirmaAdi, SablonBelgeID = await RaporSayfasiSablonuAsync(),
            Duzenlenebilir = b.Durum == BasvuruDurumu.DevamEdiyor && kayit?.SorumluOnayi != GunOnayDurumu.Onaylandi,
            CalismaKonusu = kayit?.CalismaKonusu ?? "", Icerik = kayit?.Icerik ?? ""
        });
    }

    [HttpPost]
    public async Task<IActionResult> Gun(DefterGunuFormViewModel vm, IFormFile? sayfa)
    {
        var (b, gunNo, hata) = await GunKontrolAsync(vm.BasvuruID, vm.Tarih);
        if (b is null) return NotFound();
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Index), new { basvuruId = vm.BasvuruID });
        }

        var ayar = await ayarServisi.GetirAsync();
        var kayit = await db.StajDefteriGunleri.Include(g => g.Ekler)
            .FirstOrDefaultAsync(g => g.BasvuruID == vm.BasvuruID && g.Tarih == vm.Tarih);

        // Devam durumunu öğrenci değil iş yeri sorumlusu belirler (onay sırasında). Öğrencinin yazdığı gün "Geldi" sayılır;
        // izin bildirimiyle izinli/raporlu yapılmış gün bu durumunu korur. Devamsız/izinli günlerde kısa açıklama yeterlidir.
        var devam = kayit?.DevamDurumu ?? DevamDurumu.Geldi;
        if (devam == DevamDurumu.Geldi && (vm.Icerik?.Trim().Length ?? 0) < ayar.DefterMinKarakter)
            ModelState.AddModelError(nameof(vm.Icerik), $"Günlük özet en az {ayar.DefterMinKarakter} karakter olmalıdır (şu an {vm.Icerik?.Trim().Length ?? 0}). Ayrıntılı anlatım rapor sayfasında yer alır.");

        // Staja gelinen her gün için Rapor Sayfası şablonuyla hazırlanmış sayfa (PDF) yüklenmelidir
        if (devam == DevamDurumu.Geldi && kayit?.SayfaDosyaYolu is null && (sayfa is null || sayfa.Length == 0))
            ModelState.AddModelError("sayfa", "Bu günün rapor sayfasını (Rapor Sayfası şablonuyla hazırlanmış PDF) yükleyiniz.");

        KayitliDosya? yeniSayfa = null;
        if (ModelState.IsValid && sayfa is { Length: > 0 })
        {
            var (dosyaHatasi, kayitli) = await dosyalar.KaydetAsync(sayfa, $"defter/{vm.BasvuruID}", ayar, [".pdf"]);
            if (dosyaHatasi is not null) ModelState.AddModelError("sayfa", dosyaHatasi);
            yeniSayfa = kayitli;
        }

        if (!ModelState.IsValid)
        {
            vm.GunNo = gunNo; vm.Kayit = kayit; vm.MinKarakter = ayar.DefterMinKarakter; vm.FirmaAdi = b.Firma.FirmaAdi; vm.Duzenlenebilir = true;
            vm.SablonBelgeID = await RaporSayfasiSablonuAsync();
            return View(vm);
        }

        if (kayit is null)
        {
            kayit = new StajDefteriGunu { BasvuruID = vm.BasvuruID, Tarih = vm.Tarih };
            db.StajDefteriGunleri.Add(kayit);
        }
        else
        {
            kayit.GuncellemeTarihi = DateTime.Now;
        }

        kayit.GunNo = gunNo;
        kayit.CalismaKonusu = vm.CalismaKonusu.Trim();
        kayit.Icerik = vm.Icerik!.Trim(); // ModelState geçerliyse boş değildir
        if (yeniSayfa is not null)
        {
            if (kayit.SayfaDosyaYolu is not null) dosyalar.Sil(kayit.SayfaDosyaYolu);
            kayit.SayfaDosyaAdi = yeniSayfa.DosyaAdi;
            kayit.SayfaDosyaYolu = yeniSayfa.DosyaYolu;
            kayit.SayfaDosyaBoyutu = yeniSayfa.Boyut;
        }
        // Değişen gün yeniden sorumlu onayına düşer
        kayit.SorumluOnayi = GunOnayDurumu.Bekliyor;
        kayit.OnayTarihi = null;

        await db.SaveChangesAsync();
        TempData["Basari"] = $"{gunNo}. gün ({vm.Tarih:dd.MM.yyyy}) kaydedildi ve iş yeri sorumlusunun onayına gönderildi.";
        return RedirectToAction(nameof(Gun), new { basvuruId = vm.BasvuruID, tarih = vm.Tarih.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public async Task<IActionResult> EkYukle(int gunId, IFormFile? dosya, string? aciklama)
    {
        var gun = await db.StajDefteriGunleri.Include(g => g.Basvuru)
            .FirstOrDefaultAsync(g => g.GunID == gunId && g.Basvuru.OgrenciID == OgrenciID);
        if (gun is null) return NotFound();
        if (!GunDuzenlenebilir(gun))
        {
            TempData["Hata"] = "Onaylanmış veya kapanmış bir güne ek yüklenemez.";
            return RedirectToAction(nameof(Index), new { basvuruId = gun.BasvuruID });
        }

        var ayar = await ayarServisi.GetirAsync();
        var (hata, kayit) = await dosyalar.KaydetAsync(dosya, $"defter/{gun.BasvuruID}", ayar);
        if (hata is not null)
            TempData["Hata"] = hata;
        else
        {
            db.DefterEkleri.Add(new DefterEki
            {
                GunID = gunId, DosyaAdi = kayit!.DosyaAdi, DosyaYolu = kayit.DosyaYolu,
                Aciklama = string.IsNullOrWhiteSpace(aciklama) ? null : aciklama.Trim()[..Math.Min(300, aciklama.Trim().Length)]
            });
            gun.SorumluOnayi = GunOnayDurumu.Bekliyor;
            await db.SaveChangesAsync();
            TempData["Basari"] = "Ek yüklendi.";
        }
        return RedirectToAction(nameof(Gun), new { basvuruId = gun.BasvuruID, tarih = gun.Tarih.ToString("yyyy-MM-dd") });
    }

    [HttpPost]
    public async Task<IActionResult> EkSil(int ekId)
    {
        var ek = await db.DefterEkleri.Include(e => e.Gun).ThenInclude(g => g.Basvuru)
            .FirstOrDefaultAsync(e => e.EkID == ekId && e.Gun.Basvuru.OgrenciID == OgrenciID);
        if (ek is null) return NotFound();
        if (GunDuzenlenebilir(ek.Gun))
        {
            dosyalar.Sil(ek.DosyaYolu);
            db.DefterEkleri.Remove(ek);
            await db.SaveChangesAsync();
            TempData["Basari"] = "Ek silindi.";
        }
        return RedirectToAction(nameof(Gun), new { basvuruId = ek.Gun.BasvuruID, tarih = ek.Gun.Tarih.ToString("yyyy-MM-dd") });
    }

    // Anasayfadaki "Rapor Sayfası" şablonu (öğrenciye indirme bağlantısı olarak gösterilir)
    private Task<int?> RaporSayfasiSablonuAsync() =>
        db.Belgeler.Where(x => x.YayindaMi && x.Baslik.StartsWith("Rapor Sayfas")).Select(x => (int?)x.BelgeID).FirstOrDefaultAsync();

    private static bool GunDuzenlenebilir(StajDefteriGunu g) =>
        g.Basvuru.Durum == BasvuruDurumu.DevamEdiyor && g.SorumluOnayi != GunOnayDurumu.Onaylandi;

    // Tarihin bu staja ait, geçmiş/bugün bir iş günü olup olmadığını kontrol eder
    private async Task<(StajBasvurusu? Basvuru, int GunNo, string? Hata)> GunKontrolAsync(int basvuruId, DateOnly tarih)
    {
        var b = await db.StajBasvurulari.Include(x => x.Firma)
            .FirstOrDefaultAsync(x => x.BasvuruID == basvuruId && x.OgrenciID == OgrenciID);
        if (b is null) return (null, 0, null);

        var tatiller = await ayarServisi.TatillerAsync();
        var gunler = IsGunuHesaplayici.IsGunleri(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller).ToList();
        var index = gunler.IndexOf(tarih);

        if (index < 0 && tatiller.Contains(tarih)) return (b, 0, $"{tarih:dd.MM.yyyy} resmi tatildir; izinli sayılır ve o gün staj yapılmaz.");
        if (index < 0) return (b, 0, "Seçilen tarih bu stajın iş günlerinden biri değil.");
        if (tarih > Bugun) return (b, index + 1, "Gelecek bir günün defteri doldurulamaz; staj günü günü gününe raporlanmalıdır.");
        if (b.Durum != BasvuruDurumu.DevamEdiyor && HttpContext.Request.Method == "POST")
            return (b, index + 1, "Staj defteri yalnızca staj devam ederken doldurulabilir.");

        var onayli = await db.StajDefteriGunleri.AnyAsync(g => g.BasvuruID == basvuruId && g.Tarih == tarih && g.SorumluOnayi == GunOnayDurumu.Onaylandi);
        if (onayli && HttpContext.Request.Method == "POST")
            return (b, index + 1, "Bu gün iş yeri sorumlusu tarafından onaylandığı için değiştirilemez.");

        return (b, index + 1, null);
    }
}
