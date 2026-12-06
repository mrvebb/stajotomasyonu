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

// Staj başvurularının incelenmesi: evrak kontrolü ve onay / evrak eksik / ret kararı
[Area("Komisyon")]
[Authorize(Roles = Roller.Komisyon)]
public class BasvurularController(StajDbContext db, AyarServisi ayarServisi, BasvuruKurallari kurallar, BildirimServisi bildirim) : Controller
{
    private static readonly Dictionary<string, (string Baslik, BasvuruDurumu[] Durumlar)> Sekmeler = new()
    {
        ["bekleyen"] = ("İnceleme Bekleyen", [BasvuruDurumu.Gonderildi]),
        ["eksik"] = ("Evrak Eksik", [BasvuruDurumu.EvrakEksik]),
        ["onaylanan"] = ("Onaylanan", [BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor]),
        ["reddedilen"] = ("Reddedilen", [BasvuruDurumu.Reddedildi]),
    };

    // Öğrenci / şehir / kurum / kurum türü filtreleri (Staj Takibi ile aynı sorgu); sekme sayıları da filtreye göre
    public async Task<IActionResult> Index(string sekme = "bekleyen", string? Arama = null, string? Sehir = null, int? FirmaID = null, KurumTuru? KurumTuru = null)
    {
        if (!Sekmeler.ContainsKey(sekme)) sekme = "bekleyen";
        var durumlar = Sekmeler[sekme].Durumlar;
        var filtre = new TakipFiltre { Arama = Arama, Sehir = Sehir, FirmaID = FirmaID, KurumTuru = KurumTuru };
        var filtreli = db.StajBasvurulari.Filtrele(filtre);

        ViewBag.Sekme = sekme;
        ViewBag.Sekmeler = Sekmeler.ToDictionary(s => s.Key, s => s.Value.Baslik);
        ViewBag.Sayilar = await filtreli.GroupBy(b => b.Durum).Select(g => new { g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Sayi);
        ViewBag.Durumlar = Sekmeler.ToDictionary(s => s.Key, s => s.Value.Durumlar);
        ViewBag.Filtre = filtre;
        var (sehirler, firmalar) = await TakipSorgusu.SehirVeKurumSecenekleriAsync(db, FirmaID);
        ViewBag.Sehirler = sehirler;
        ViewBag.Firmalar = firmalar;

        var liste = await filtreli.Where(b => durumlar.Contains(b.Durum))
            .OrderBy(b => b.GonderimTarihi)
            .SatiraDonustur()
            .ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || b.Durum == BasvuruDurumu.Taslak) return NotFound();

        var ayar = await ayarServisi.GetirAsync();
        var tipler = await db.EvrakTipleri.AsNoTracking().ToListAsync();
        var vm = new KomisyonBasvuruDetayViewModel
        {
            Basvuru = b,
            Ayar = ayar,
            EksikEvraklar = BasvuruKurallari.EksikEvraklar(b, BasvuruKurallari.GonderimEvraklari(b), tipler),
            KuralUyarilari = await kurallar.KontrolEtAsync(b, b.Ogrenci, b.Firma, b.Donem, ayar, gonderim: false),
            OgrencininDigerStajlari = await db.StajBasvurulari.Include(x => x.Firma)
                .Where(x => x.OgrenciID == b.OgrenciID && x.BasvuruID != id && x.Durum != BasvuruDurumu.Taslak)
                .AsNoTracking().ToListAsync()
        };

        // Yönerge 7-h: başvuru, başlangıçtan en az 4 hafta önce yapılmış mı?
        if (b.GonderimTarihi is DateTime gonderim && DateOnly.FromDateTime(gonderim).AddDays(7 * ayar.MinBasvuruOnceHafta) > b.BaslangicTarihi)
            vm.KuralUyarilari.Add($"Başvuru, staj başlangıcından {ayar.MinBasvuruOnceHafta} haftadan daha kısa süre önce gönderilmiş ({gonderim:dd.MM.yyyy}).");

        vm.OnayEngeli = OnayEngeli(b, vm.EksikEvraklar);
        return View(vm);
    }

    [HttpPost]
    public async Task<IActionResult> EvrakKarar(int evrakId, bool onay, string? redNedeni)
    {
        var evrak = await db.StajEvraklari.Include(e => e.EvrakTipi).Include(e => e.Basvuru)
            .FirstOrDefaultAsync(e => e.EvrakID == evrakId);
        if (evrak is null) return NotFound();

        if (!onay && string.IsNullOrWhiteSpace(redNedeni))
        {
            TempData["Hata"] = "Reddetme nedenini yazınız.";
            return GeriDon(evrak.BasvuruID);
        }

        evrak.Durum = onay ? EvrakDurumu.Onaylandi : EvrakDurumu.Reddedildi;
        evrak.RedNedeni = onay ? null : redNedeni!.Trim();
        evrak.InceleyenKullaniciID = User.KullaniciID();
        evrak.IncelemeTarihi = DateTime.Now;

        if (!onay)
            await bildirim.OgrenciyeAsync(evrak.Basvuru.OgrenciID, "Evrakınız reddedildi",
                $"{evrak.EvrakTipi.Ad}: {evrak.RedNedeni}", $"/Ogrenci/Basvuru/Detay/{evrak.BasvuruID}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{evrak.EvrakTipi.Ad} {(onay ? "onaylandı" : "reddedildi")}.";
        return GeriDon(evrak.BasvuruID);
    }

    // Akış diyagramı 6. adım: komisyon staj yerinin uygunluğuna karar verir
    [HttpPost]
    public async Task<IActionResult> Karar(int id, KararSonucu sonuc, string? gerekce)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null) return NotFound();
        if (b.Durum != BasvuruDurumu.Gonderildi)
        {
            TempData["Hata"] = "Bu başvuru için karar verilemez; durum: " + b.Durum.GorunenAd();
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (sonuc is not (KararSonucu.Onaylandi or KararSonucu.EvrakEksik or KararSonucu.Reddedildi))
            return BadRequest();
        if (sonuc != KararSonucu.Onaylandi && string.IsNullOrWhiteSpace(gerekce))
        {
            TempData["Hata"] = "Evrak eksik ve ret kararlarında öğrenciye iletilecek gerekçe zorunludur.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        if (sonuc == KararSonucu.Onaylandi)
        {
            var tipler = await db.EvrakTipleri.ToListAsync();
            var engel = OnayEngeli(b, BasvuruKurallari.EksikEvraklar(b, BasvuruKurallari.GonderimEvraklari(b), tipler));
            if (engel is not null)
            {
                TempData["Hata"] = engel;
                return RedirectToAction(nameof(Detay), new { id });
            }
            // Zorunlu evraklar karar ile birlikte onaylanmış sayılır
            foreach (var e in b.Evraklar.Where(e => e.Durum == EvrakDurumu.Bekliyor))
            {
                e.Durum = EvrakDurumu.Onaylandi;
                e.InceleyenKullaniciID = User.KullaniciID();
                e.IncelemeTarihi = DateTime.Now;
            }
        }

        b.Durum = sonuc switch
        {
            KararSonucu.Onaylandi => BasvuruDurumu.KomisyonOnayladi,
            KararSonucu.EvrakEksik => BasvuruDurumu.EvrakEksik,
            _ => BasvuruDurumu.Reddedildi
        };
        b.GuncellemeTarihi = DateTime.Now;
        b.Kararlar.Add(new KomisyonKarari
        {
            UyeID = User.ProfilID(), KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = sonuc,
            Gerekce = string.IsNullOrWhiteSpace(gerekce) ? null : gerekce.Trim()
        });

        var link = $"/Ogrenci/Basvuru/Detay/{id}";
        switch (sonuc)
        {
            case KararSonucu.Onaylandi:
                await bildirim.OgrenciyeAsync(b.OgrenciID, "Staj başvurunuz onaylandı",
                    $"{b.StajAsamasi.GorunenAd()} – {b.Firma.FirmaAdi} başvurunuz komisyon tarafından onaylandı."
                    + (b.Firma.YurtDisiMi ? "" : " Başvurunuz sigorta (SGK) girişi için KPTO'ya gönderildi."), link);
                if (!b.Firma.YurtDisiMi)
                    await bildirim.RoleAsync(Rol.Kpto, "KPTO'ya yeni başvuru: SGK işe giriş yapılacak",
                        $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) – staj başlangıcı {b.BaslangicTarihi:dd.MM.yyyy}, {b.Firma.FirmaAdi}.", "/Kpto/Panel");
                await bildirim.SorumluyaAsync(b.SorumluID, "Yeni stajyer",
                    $"{b.Ogrenci.Kullanici.AdSoyad} {b.BaslangicTarihi:dd.MM.yyyy} tarihinde stajına başlayacak. Staj defterini bu sistem üzerinden onaylayacaksınız.", "/Sorumlu/Stajyerler");
                break;
            case KararSonucu.EvrakEksik:
                await bildirim.OgrenciyeAsync(b.OgrenciID, "Başvurunuzda eksik evrak var", gerekce!.Trim(), link);
                break;
            default:
                await bildirim.OgrenciyeAsync(b.OgrenciID, "Staj başvurunuz reddedildi", gerekce!.Trim(), link);
                break;
        }

        await db.SaveChangesAsync();
        TempData["Basari"] = sonuc == KararSonucu.Onaylandi && !b.Firma.YurtDisiMi
            ? "Başvuru onaylandı ve sigorta girişi için KPTO'ya gönderildi. Öğrenciye bildirim gönderildi."
            : $"Karar kaydedildi: {sonuc.GorunenAd()}. Öğrenciye bildirim gönderildi.";
        return RedirectToAction(nameof(Index));
    }

    private static string? OnayEngeli(StajBasvurusu b, List<string> eksikEvraklar)
    {
        if (b.Firma.OnayDurumu != FirmaOnayDurumu.Uygun)
            return $"Önce kurumun (\"{b.Firma.FirmaAdi}\") staj yeri olarak uygunluğuna karar veriniz.";
        if (b.Sorumlu is null)
            return "Başvuruda iş yeri sorumlusu belirtilmemiş.";
        if (eksikEvraklar.Count > 0)
            return "Eksik veya reddedilmiş zorunlu evrak var: " + string.Join(", ", eksikEvraklar);
        return null;
    }

    private IActionResult GeriDon(int basvuruId)
    {
        var onceki = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(onceki, UriKind.Absolute, out var uri) && Url.IsLocalUrl(uri.PathAndQuery))
            return LocalRedirect(uri.PathAndQuery);
        return RedirectToAction(nameof(Detay), new { id = basvuruId });
    }
}
