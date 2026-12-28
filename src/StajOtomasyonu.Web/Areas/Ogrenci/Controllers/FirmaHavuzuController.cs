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

// Komisyonun staj yeri olarak uygun bulduğu firmalar ve bu firmaların yayındaki staj ilanları
[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class FirmaHavuzuController(StajDbContext db, AyarServisi ayarServisi, DosyaServisi dosyalar, BildirimServisi bildirim, AnketServisi anketServisi) : Controller
{
    private int OgrenciID => User.ProfilID();
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> Index(string? arama, string? sehir, FaaliyetAlani? alan)
    {
        var bugun = Bugun;
        var q = db.Firmalar.Where(f => f.OnayDurumu == FirmaOnayDurumu.Uygun);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(f => f.FirmaAdi.Contains(a) || (f.Sektor != null && f.Sektor.Contains(a)));
        }
        if (!string.IsNullOrWhiteSpace(sehir)) q = q.Where(f => f.Sehir == sehir);
        if (alan is FaaliyetAlani fa) q = q.Where(f => f.FaaliyetAlani == fa);

        var vm = new FirmaHavuzuViewModel
        {
            Arama = arama, Sehir = sehir, Alan = alan,
            Sehirler = Iller.FiltreListesi(await db.Firmalar.Where(f => f.OnayDurumu == FirmaOnayDurumu.Uygun).Select(f => f.Sehir).Distinct().ToListAsync()),
            Firmalar = (await q
                .Select(f => new HavuzFirmasi(f.FirmaID, f.FirmaAdi, f.FaaliyetAlani, f.Sektor, f.Sehir, f.YurtDisiMi,
                    f.Basvurular.Count(b => IstatistikServisi.StajaBaslamis.Contains(b.Durum)),
                    f.Basvurular.Count(b => b.Durum == BasvuruDurumu.Basarili),
                    f.Ilanlar.Count(i => i.YayindaMi && i.SonBasvuruTarihi >= bugun)))
                .AsNoTracking().ToListAsync())
                .OrderByDescending(f => f.AktifIlanSayisi).ThenByDescending(f => f.StajyerSayisi).ThenBy(f => f.FirmaAdi)
                .ToList(),
            Ilanlar = await AktifIlanlar()
                .Where(i => (string.IsNullOrEmpty(sehir) || i.Firma.Sehir == sehir) && (alan == null || i.FaaliyetAlani == alan))
                .OrderBy(i => i.SonBasvuruTarihi).Take(20).ToListAsync(),
        };
        vm.Puanlar = await anketServisi.PuanlarAsync();
        vm.IlanDurumlari = await IlanDurumlariAsync(vm.Ilanlar.Select(i => i.IlanID));
        return View(vm);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var firma = await db.Firmalar.AsNoTracking().FirstOrDefaultAsync(f => f.FirmaID == id && f.OnayDurumu == FirmaOnayDurumu.Uygun);
        if (firma is null) return NotFound();

        var stajlar = await db.StajBasvurulari.Where(b => b.FirmaID == id && IstatistikServisi.StajaBaslamis.Contains(b.Durum))
            .Select(b => new { b.Durum, b.Departman }).ToListAsync();

        var ilanlar = await AktifIlanlar().Where(i => i.FirmaID == id).OrderBy(i => i.SonBasvuruTarihi).ToListAsync();
        return View(new FirmaHavuzuDetayViewModel
        {
            Firma = firma,
            Ilanlar = ilanlar,
            IlanDurumlari = await IlanDurumlariAsync(ilanlar.Select(i => i.IlanID)),
            Anket = await anketServisi.OzetAsync(id, isimli: false),
            StajyerSayisi = stajlar.Count,
            BasariliSayisi = stajlar.Count(s => s.Durum == BasvuruDurumu.Basarili),
            Departmanlar = stajlar.Select(s => s.Departman).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(d => d).ToList(),
        });
    }

    // ---------------- İlana başvuru ----------------
    // Öğrenci ilana başvurur → firmanın sorumlularına bildirim gider → sorumlu kabul/ret verir.
    // Kabul edilen öğrenci staj başvurusunu o firma ve sorumluyla hazırlar (Basvuru/Yeni?ilanBasvuruId=..).

    public async Task<IActionResult> Basvurularim()
    {
        var liste = await db.IlanBasvurulari
            .Where(b => b.OgrenciID == OgrenciID)
            .Include(b => b.Ilan).ThenInclude(i => i.Firma)
            .Include(b => b.StajBasvurulari)
            .Include(b => b.CevaplayanSorumlu).ThenInclude(s => s!.Kullanici)
            .OrderByDescending(b => b.BasvuruTarihi)
            .AsNoTracking().ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Basvur(int id)
    {
        var ilan = await AktifIlanlar().FirstOrDefaultAsync(i => i.IlanID == id);
        if (ilan is null) return NotFound();
        if (await BasvuruEngeliAsync(ilan) is string engel)
        {
            TempData["Hata"] = engel;
            return RedirectToAction(nameof(Detay), new { id = ilan.FirmaID });
        }
        return View(new IlanBasvuruFormViewModel { IlanID = id, Ilan = ilan });
    }

    [HttpPost]
    public async Task<IActionResult> Basvur(IlanBasvuruFormViewModel vm)
    {
        var ilan = await AktifIlanlar().FirstOrDefaultAsync(i => i.IlanID == vm.IlanID);
        if (ilan is null) return NotFound();
        if (await BasvuruEngeliAsync(ilan) is string engel)
        {
            TempData["Hata"] = engel;
            return RedirectToAction(nameof(Detay), new { id = ilan.FirmaID });
        }

        KayitliDosya? cv = null;
        if (ModelState.IsValid && vm.Cv is { Length: > 0 })
        {
            var (hata, kayit) = await dosyalar.KaydetAsync(vm.Cv, $"ilan-basvurulari/{ilan.IlanID}", await ayarServisi.GetirAsync(), [".pdf"]);
            if (hata is not null) ModelState.AddModelError(nameof(vm.Cv), hata);
            cv = kayit;
        }
        if (!ModelState.IsValid)
        {
            vm.Ilan = ilan;
            return View(vm);
        }

        // Daha önce başvurup geri çektiyse aynı kayıt yeniden açılır
        var basvuru = await db.IlanBasvurulari.FirstOrDefaultAsync(b => b.IlanID == ilan.IlanID && b.OgrenciID == OgrenciID);
        if (basvuru is null)
        {
            basvuru = new IlanBasvurusu { IlanID = ilan.IlanID, OgrenciID = OgrenciID };
            db.IlanBasvurulari.Add(basvuru);
        }
        else if (basvuru.CvDosyaYolu is not null && cv is not null)
            dosyalar.Sil(basvuru.CvDosyaYolu);

        basvuru.Durum = IlanBasvuruDurumu.Bekliyor;
        basvuru.BasvuruTarihi = DateTime.Now;
        basvuru.Not = string.IsNullOrWhiteSpace(vm.Not) ? null : vm.Not.Trim();
        basvuru.CevapTarihi = null;
        basvuru.CevaplayanSorumluID = null;
        basvuru.CevapNotu = null;
        if (cv is not null)
        {
            basvuru.CvDosyaAdi = cv.DosyaAdi;
            basvuru.CvDosyaYolu = cv.DosyaYolu;
        }

        var ogrenci = await db.Ogrenciler.Include(o => o.Kullanici).AsNoTracking().FirstAsync(o => o.OgrenciID == OgrenciID);
        await FirmaSorumlularinaAsync(ilan.FirmaID, "Staj ilanınıza yeni başvuru",
            $"{ogrenci.Kullanici.AdSoyad} ({ogrenci.Sinif}. sınıf) \"{ilan.Baslik}\" ilanınıza başvurdu. Başvuruyu inceleyip kabul ya da ret veriniz.",
            $"/Sorumlu/Ilanlar/Basvuranlar/{ilan.IlanID}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"\"{ilan.Baslik}\" ilanına başvurdunuz. Kurum kararını verdiğinde bildirim alacaksınız.";
        return RedirectToAction(nameof(Basvurularim));
    }

    [HttpPost]
    public async Task<IActionResult> GeriCek(int id)
    {
        var basvuru = await db.IlanBasvurulari.Include(b => b.Ilan)
            .FirstOrDefaultAsync(b => b.IlanBasvuruID == id && b.OgrenciID == OgrenciID);
        if (basvuru is null) return NotFound();
        if (basvuru.Durum is not (IlanBasvuruDurumu.Bekliyor or IlanBasvuruDurumu.KabulEdildi))
        {
            TempData["Hata"] = "Bu başvuru geri çekilemez.";
            return RedirectToAction(nameof(Basvurularim));
        }
        // Bu kabulle okula yapılmış ve sürmekte olan staj başvurusu varsa önce o iptal edilmeli
        if (await db.StajBasvurulari.AnyAsync(s => s.IlanBasvuruID == id && !Durumlar.Pasif.Contains(s.Durum)))
        {
            TempData["Hata"] = "Bu ilan için okula yaptığınız staj başvurusu sürüyor. Vazgeçtiyseniz önce staj başvurunuzu iptal ediniz (taslaksa siliniz).";
            return RedirectToAction(nameof(Basvurularim));
        }

        var kabulEdilmisti = basvuru.Durum == IlanBasvuruDurumu.KabulEdildi;
        basvuru.Durum = IlanBasvuruDurumu.GeriCekildi;
        var ad = await db.Ogrenciler.Where(o => o.OgrenciID == OgrenciID).Select(o => o.Kullanici.Ad + " " + o.Kullanici.Soyad).FirstAsync();
        await FirmaSorumlularinaAsync(basvuru.Ilan.FirmaID, "İlan başvurusu geri çekildi",
            $"{ad}, \"{basvuru.Ilan.Baslik}\" ilanına yaptığı başvuruyu geri çekti.{(kabulEdilmisti ? " Kabul ettiğiniz bu öğrencinin yeri kontenjanda yeniden açıldı." : "")}",
            $"/Sorumlu/Ilanlar/Basvuranlar/{basvuru.IlanID}");
        await db.SaveChangesAsync();

        TempData["Basari"] = "Başvurunuz geri çekildi.";
        return RedirectToAction(nameof(Basvurularim));
    }

    // Başvuruya engel bir durum varsa açıklaması, yoksa null
    private async Task<string?> BasvuruEngeliAsync(StajIlani ilan)
    {
        var ayar = await ayarServisi.GetirAsync();
        var yariyil = await db.Ogrenciler.Where(o => o.OgrenciID == OgrenciID).Select(o => o.TamamlananYariyil).FirstAsync();
        if (yariyil < ayar.MinYariyil)
            return $"Staja başvurabilmek için en az {ayar.MinYariyil} yarıyıl tamamlamış olmanız gerekir (Yönerge Madde 5-c).";

        var mevcut = await db.IlanBasvurulari.Where(b => b.IlanID == ilan.IlanID && b.OgrenciID == OgrenciID)
            .Select(b => (IlanBasvuruDurumu?)b.Durum).FirstOrDefaultAsync();
        if (mevcut is IlanBasvuruDurumu d && d != IlanBasvuruDurumu.GeriCekildi)
            return $"Bu ilana zaten başvurdunuz (durum: {d.GorunenAd()}).";

        var kabul = await db.IlanBasvurulari.CountAsync(b => b.IlanID == ilan.IlanID && b.Durum == IlanBasvuruDurumu.KabulEdildi);
        if (kabul >= ilan.Kontenjan)
            return "Bu ilanın kontenjanı doldu; yeni başvuru alınmıyor.";
        return null;
    }

    private async Task<Dictionary<int, IlanOgrenciDurumu>> IlanDurumlariAsync(IEnumerable<int> ilanIdleri)
    {
        var idler = ilanIdleri.ToList();
        var basvurular = await db.IlanBasvurulari.Where(b => idler.Contains(b.IlanID))
            .Select(b => new { b.IlanID, b.OgrenciID, b.Durum }).ToListAsync();
        var kontenjanlar = await db.StajIlanlari.Where(i => idler.Contains(i.IlanID)).Select(i => new { i.IlanID, i.Kontenjan }).ToListAsync();
        return kontenjanlar.ToDictionary(i => i.IlanID, i => new IlanOgrenciDurumu(
            basvurular.Where(b => b.IlanID == i.IlanID && b.OgrenciID == OgrenciID).Select(b => (IlanBasvuruDurumu?)b.Durum).FirstOrDefault(),
            basvurular.Count(b => b.IlanID == i.IlanID && b.Durum == IlanBasvuruDurumu.KabulEdildi) >= i.Kontenjan));
    }

    // İlanları firmanın tüm sorumluları birlikte yönettiği için bildirim hepsine gider
    private async Task FirmaSorumlularinaAsync(int firmaId, string baslik, string mesaj, string link)
    {
        var kullanicilar = await db.IsyeriSorumlulari.Where(s => s.FirmaID == firmaId && s.Kullanici.AktifMi).Select(s => s.KullaniciID).ToListAsync();
        foreach (var k in kullanicilar)
            bildirim.Ekle(k, baslik, mesaj, link);
    }

    private IQueryable<StajIlani> AktifIlanlar()
    {
        var bugun = Bugun;
        return db.StajIlanlari.Include(i => i.Firma)
            .Where(i => i.YayindaMi && i.SonBasvuruTarihi >= bugun && i.Firma.OnayDurumu == FirmaOnayDurumu.Uygun)
            .AsNoTracking();
    }
}
