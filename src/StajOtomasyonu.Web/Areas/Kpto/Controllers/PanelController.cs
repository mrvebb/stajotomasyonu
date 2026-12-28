using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.KptoPaneli.Controllers;

// KPTO: komisyonun onaylayıp KPTO'ya gönderdiği stajyerlerin SGK işe giriş ve işten ayrılış bildirgelerinin takibi
// ve staj ücreti dekontlarının kontrolü. Bildirgenin kendisi SGK E-Bildirge sisteminden verilir; burada tarihi,
// belge numarası ve PDF'i işlenir. Öğrencinin gönderimden sonra yaptığı düzenlemeler ve izin uzatmaları da burada görünür.
[Area("Kpto")]
[Authorize(Roles = Roller.Kpto)]
public class PanelController(StajDbContext db, AyarServisi ayarServisi, DosyaServisi dosyalar, BildirimServisi bildirim) : Controller
{
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    public async Task<IActionResult> Index(string? sekme, string? arama)
    {
        var ayar = await ayarServisi.GetirAsync();
        var q = db.StajBasvurulari
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.Firma).Include(b => b.Donem)
            .Include(b => b.Kararlar)
            .Include(b => b.Duzenlemeler)
            .Include(b => b.Izinler)
            .AsSplitQuery()
            .Where(b => !b.Firma.YurtDisiMi);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(b => (b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad).Contains(a) || b.Ogrenci.OgrenciNo.Contains(a) || b.Ogrenci.TCKN.Contains(a));
        }

        var girisDurumlari = SgkKurallari.GirisGerekenDurumlar;
        var giris = await q.Where(b => b.SgkGirisTarihi == null && girisDurumlari.Contains(b.Durum))
            .OrderBy(b => b.BaslangicTarihi).AsNoTracking().ToListAsync();
        var cikis = (await q.Where(b => b.SgkGirisTarihi != null && b.SgkCikisTarihi == null).AsNoTracking().ToListAsync())
            .OrderBy(SgkKurallari.OnerilenCikisTarihi).ToList();
        var tamamlanan = await q.Where(b => b.SgkCikisTarihi != null)
            .OrderByDescending(b => b.SgkCikisKayitTarihi).Take(100).AsNoTracking().ToListAsync();

        return View(new KptoPanelViewModel
        {
            Sekme = sekme is "cikis" or "tamamlanan" ? sekme : "giris",
            Arama = arama,
            Bugun = Bugun,
            HatirlatmaGun = ayar.SgkHatirlatmaGun,
            CikisSuresiGun = ayar.SgkCikisSuresiGun,
            GirisBekleyen = giris,
            CikisBekleyen = cikis,
            Tamamlanan = tamamlanan,
            KomisyonaGonderilmemis = await db.StajBasvurulari.CountAsync(b => b.SgkGirisTarihi != null && b.SgkListesiID == null),
            GonderilenListeler = await db.SgkListeleri.Include(l => l.GonderenKullanici)
                .OrderByDescending(l => l.GonderimTarihi).Take(10).AsNoTracking().ToListAsync(),
        });
    }

    // Sigorta girişi yapılmış ve komisyona henüz gönderilmemiş öğrenciler Excel listesi olarak komisyona gönderilir.
    // Liste dosya olarak saklanır; gönderilen başvurular işaretlenir ve sonraki listede tekrar yer almaz.
    [HttpPost]
    public async Task<IActionResult> KomisyonaGonder()
    {
        var basvurular = await db.StajBasvurulari
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.Firma).Include(b => b.Donem).Include(b => b.SgkGirisYapan)
            .Where(b => b.SgkGirisTarihi != null && b.SgkListesiID == null)
            .OrderBy(b => b.SgkGirisTarihi).ThenBy(b => b.Ogrenci.OgrenciNo)
            .AsSplitQuery()
            .ToListAsync();
        if (basvurular.Count == 0)
        {
            TempData["Hata"] = "Komisyona gönderilmemiş sigorta girişi yok.";
            return RedirectToAction(nameof(Index), new { sekme = "cikis" });
        }

        var simdi = DateTime.Now;
        var excel = new ExcelTablosu("SGK Girişleri")
            .Aciklama($"SGK işe giriş bildirimi yapılan stajyerler · KPTO → Staj Komisyonu · {simdi:dd.MM.yyyy HH:mm} · {basvurular.Count} öğrenci")
            .BosSatir()
            .Basliklar("Öğrenci No", "Ad Soyad", "T.C. Kimlik No", "Sınıf", "Staj", "Dönem", "Kurum", "Şehir",
                "Staj Başlangıç", "Staj Bitiş", "İş Günü", "SGK Giriş Tarihi", "Sigorta Bitiş", "SGK Belge No", "SGK Çıkış Tarihi", "İşlemi Yapan", "İşlem Tarihi");
        foreach (var b in basvurular)
            excel.Ekle(b.Ogrenci.OgrenciNo, b.Ogrenci.Kullanici.AdSoyad, b.Ogrenci.TCKN, (int)b.Ogrenci.Sinif,
                b.StajAsamasi.GorunenAd(), $"{b.Donem.AkademikYil} {b.Donem.DonemTipi.GorunenAd()}", b.Firma.FirmaAdi, b.Firma.Sehir,
                b.BaslangicTarihi, b.BitisTarihi, b.ToplamIsGunu, b.SgkGirisTarihi, SgkKurallari.OnerilenCikisTarihi(b), b.SgkBelgeNo, b.SgkCikisTarihi,
                b.SgkGirisYapan?.AdSoyad, b.SgkGirisKayitTarihi);

        var dosyaAdi = $"SGK-Giris-Listesi-{simdi:yyyy-MM-dd-HHmm}.xlsx";
        var kayit = await dosyalar.KaydetAsync(excel.Olustur(), "sgk-listeleri", dosyaAdi);
        var liste = new SgkListesi
        {
            GonderimTarihi = simdi, GonderenKullaniciID = User.KullaniciID(), KayitSayisi = basvurular.Count,
            DosyaAdi = dosyaAdi, DosyaYolu = kayit.DosyaYolu
        };
        foreach (var b in basvurular) b.SgkListesi = liste;
        db.SgkListeleri.Add(liste);
        await bildirim.KomisyonaAsync("KPTO sigorta giriş listesi gönderdi",
            $"KPTO, SGK işe girişi yapılan {basvurular.Count} öğrencinin listesini Excel olarak gönderdi ({dosyaAdi}).",
            "/Komisyon/SgkListeleri");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{basvurular.Count} öğrencinin SGK giriş listesi Excel olarak staj komisyonuna gönderildi.";
        return RedirectToAction(nameof(Index), new { sekme = "cikis" });
    }

    [HttpPost]
    public async Task<IActionResult> Giris(int id, DateOnly? tarih, string? belgeNo, IFormFile? dosya)
    {
        var b = await BasvuruAsync(id);
        if (b is null) return NotFound();

        var hata = SgkKurallari.GirisHatasi(b, tarih);
        KayitliDosya? kayit = null;
        if (hata is null && dosya is { Length: > 0 })
            (hata, kayit) = await dosyalar.KaydetAsync(dosya, $"basvurular/{id}", await ayarServisi.GetirAsync(), [".pdf"]);
        if (hata is not null)
        {
            TempData["Hata"] = $"{b.Ogrenci.Kullanici.AdSoyad}: {hata}";
            return RedirectToAction(nameof(Index), new { sekme = "giris" });
        }

        var ilkKayit = b.SgkGirisTarihi is null;
        b.SgkGirisTarihi = tarih;
        b.SgkGirisKayitTarihi = DateTime.Now;
        b.SgkGirisYapanKullaniciID = User.KullaniciID();
        b.SgkBelgeNo = string.IsNullOrWhiteSpace(belgeNo) ? null : belgeNo.Trim()[..Math.Min(50, belgeNo.Trim().Length)];

        // Bildirge PDF'i öğrencinin "SGK İşe Giriş Bildirgesi" evrakı olarak eklenir; öğrencinin ayrıca yüklemesi gerekmez
        if (kayit is not null)
        {
            var tip = await db.EvrakTipleri.FirstAsync(t => t.Kod == EvrakKodlari.Sgk);
            b.Evraklar.Add(new StajEvraki
            {
                EvrakTipiID = tip.EvrakTipiID, DosyaAdi = kayit.DosyaAdi, DosyaYolu = kayit.DosyaYolu, DosyaBoyutu = kayit.Boyut,
                IcerikTipi = kayit.IcerikTipi, YukleyenKullaniciID = User.KullaniciID(), Durum = EvrakDurumu.Onaylandi,
                InceleyenKullaniciID = User.KullaniciID(), IncelemeTarihi = DateTime.Now
            });
        }

        if (ilkKayit)
            await bildirim.OgrenciyeAsync(b.OgrenciID, "SGK işe girişiniz yapıldı",
                $"{b.StajAsamasi.GorunenAd()} – {b.Firma.FirmaAdi} stajınız için sigorta başlangıcınız {tarih:dd.MM.yyyy}. Staj başlangıç günü stajınızı sistemden başlatabilirsiniz.",
                $"/Ogrenci/Basvuru/Detay/{id}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{b.Ogrenci.Kullanici.AdSoyad} için SGK işe giriş kaydedildi ({tarih:dd.MM.yyyy}).";
        return RedirectToAction(nameof(Index), new { sekme = "giris" });
    }

    [HttpPost]
    public async Task<IActionResult> Cikis(int id, DateOnly? tarih)
    {
        var b = await BasvuruAsync(id);
        if (b is null) return NotFound();

        if (SgkKurallari.CikisHatasi(b, tarih) is string hata)
        {
            TempData["Hata"] = $"{b.Ogrenci.Kullanici.AdSoyad}: {hata}";
            return RedirectToAction(nameof(Index), new { sekme = "cikis" });
        }

        b.SgkCikisTarihi = tarih;
        b.SgkCikisKayitTarihi = DateTime.Now;
        b.SgkCikisYapanKullaniciID = User.KullaniciID();
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{b.Ogrenci.Kullanici.AdSoyad} için SGK işten ayrılış kaydedildi ({tarih:dd.MM.yyyy}).";
        return RedirectToAction(nameof(Index), new { sekme = "cikis" });
    }

    // Sigorta bitişine gün ekler. Yalnızca sigortayı etkiler: staj tarihleri, iş günü ve staj defteri değişmez.
    [HttpPost]
    public async Task<IActionResult> SigortaUzat(int id, int ekGun, string? neden)
    {
        var b = await BasvuruAsync(id);
        if (b is null) return NotFound();
        var sekme = b.SgkGirisTarihi is null ? "giris" : "cikis";

        // Tam sayı olmayan değer 0'a dönüşüp eklemeyi sessizce kaldırmasın
        var hata = ModelState.IsValid && Request.Form.ContainsKey(nameof(ekGun)) ? SgkKurallari.UzatmaHatasi(b, ekGun, neden) : "Eklenecek gün sayısını giriniz.";
        if (hata is not null)
        {
            TempData["Hata"] = $"{b.Ogrenci.Kullanici.AdSoyad}: {hata}";
            return RedirectToAction(nameof(Index), new { sekme });
        }

        var eskiBitis = SgkKurallari.SigortaBitisi(b);
        b.SgkEkGun = ekGun;
        b.SgkEkGunNedeni = ekGun == 0 ? null : neden!.Trim()[..Math.Min(300, neden.Trim().Length)];
        var yeniBitis = SgkKurallari.SigortaBitisi(b);
        if (eskiBitis != yeniBitis)
            await bildirim.OgrenciyeAsync(b.OgrenciID, "Sigorta bitiş tarihiniz değişti",
                $"{b.StajAsamasi.GorunenAd()} – {b.Firma.FirmaAdi}: sigorta bitişiniz KPTO tarafından {eskiBitis:dd.MM.yyyy} → {yeniBitis:dd.MM.yyyy} olarak değiştirildi. "
                + $"Staj tarihleriniz değişmedi (staj bitişi {b.BitisTarihi:dd.MM.yyyy}).", $"/Ogrenci/Basvuru/Detay/{id}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{b.Ogrenci.Kullanici.AdSoyad}: sigorta bitişi {yeniBitis:dd.MM.yyyy} oldu. Staj bitişi değişmedi ({b.BitisTarihi:dd.MM.yyyy}).";
        return RedirectToAction(nameof(Index), new { sekme });
    }

    // Yanlış işlenen kaydı geri almak için (bildirge SGK'da ayrıca düzeltilmelidir)
    [HttpPost]
    public async Task<IActionResult> GeriAl(int id, string islem)
    {
        var b = await BasvuruAsync(id);
        if (b is null) return NotFound();
        if (islem == "cikis")
        {
            b.SgkCikisTarihi = null; b.SgkCikisKayitTarihi = null; b.SgkCikisYapanKullaniciID = null;
        }
        else if (b.SgkCikisTarihi is null)
        {
            b.SgkGirisTarihi = null; b.SgkGirisKayitTarihi = null; b.SgkGirisYapanKullaniciID = null; b.SgkBelgeNo = null;
            // Düzeltilen giriş yeniden işlendiğinde bir sonraki listeyle komisyona tekrar gönderilir
            b.SgkListesiID = null;
        }
        await db.SaveChangesAsync();
        TempData["Basari"] = "Kayıt geri alındı. SGK E-Bildirge'deki bildirgeyi de düzeltmeyi unutmayınız.";
        return RedirectToAction(nameof(Index), new { sekme = islem == "cikis" ? "tamamlanan" : "cikis" });
    }

    // ---------------- Staj ücreti dekontları ----------------

    public async Task<IActionResult> Dekontlar(string? sekme, string? arama)
    {
        var q = db.StajEvraklari
            .Include(e => e.EvrakTipi)
            .Include(e => e.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(e => e.Basvuru).ThenInclude(b => b.Firma)
            .Where(e => e.EvrakTipi.Kod == EvrakKodlari.Dekont);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(e => (e.Basvuru.Ogrenci.Kullanici.Ad + " " + e.Basvuru.Ogrenci.Kullanici.Soyad).Contains(a)
                             || e.Basvuru.Ogrenci.OgrenciNo.Contains(a) || e.Basvuru.Firma.FirmaAdi.Contains(a));
        }

        sekme = sekme is "tumu" or "bekleniyor" ? sekme : "bekleyen";
        var bekleyenSayisi = await q.CountAsync(e => e.Durum == EvrakDurumu.Bekliyor);
        if (sekme == "bekleyen") q = q.Where(e => e.Durum == EvrakDurumu.Bekliyor);

        // Staj ücreti aldığını bildirip henüz geçerli dekont yüklemeyenler
        var beklenenQ = db.StajBasvurulari.Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici).Include(b => b.Firma)
            .Where(b => b.UcretAliyorMu == true && b.Durum != BasvuruDurumu.IptalEdildi
                        && !b.Evraklar.Any(e => e.EvrakTipi.Kod == EvrakKodlari.Dekont && e.Durum != EvrakDurumu.Reddedildi));
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            beklenenQ = beklenenQ.Where(b => (b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad).Contains(a)
                                             || b.Ogrenci.OgrenciNo.Contains(a) || b.Firma.FirmaAdi.Contains(a));
        }

        return View(new KptoDekontViewModel
        {
            Sekme = sekme,
            Arama = arama,
            BekleyenSayisi = bekleyenSayisi,
            Dekontlar = sekme == "bekleniyor" ? [] : await q.OrderByDescending(e => e.YuklenmeTarihi).Take(300).AsNoTracking().ToListAsync(),
            DekontuBeklenenler = await beklenenQ.OrderBy(b => b.BaslangicTarihi).AsNoTracking().ToListAsync()
        });
    }

    [HttpPost]
    public async Task<IActionResult> DekontKarar(int evrakId, bool onay, string? redNedeni)
    {
        var e = await db.StajEvraklari.Include(x => x.EvrakTipi).Include(x => x.Basvuru).ThenInclude(b => b.Firma)
            .FirstOrDefaultAsync(x => x.EvrakID == evrakId && x.EvrakTipi.Kod == EvrakKodlari.Dekont);
        if (e is null) return NotFound();
        if (!onay && string.IsNullOrWhiteSpace(redNedeni))
        {
            TempData["Hata"] = "Dekontu reddetme nedenini yazınız.";
            return RedirectToAction(nameof(Dekontlar));
        }

        e.Durum = onay ? EvrakDurumu.Onaylandi : EvrakDurumu.Reddedildi;
        e.RedNedeni = onay ? null : redNedeni!.Trim()[..Math.Min(1000, redNedeni.Trim().Length)];
        e.InceleyenKullaniciID = User.KullaniciID();
        e.IncelemeTarihi = DateTime.Now;
        if (!onay)
            await bildirim.OgrenciyeAsync(e.Basvuru.OgrenciID, "Staj ücreti dekontunuz reddedildi",
                $"{e.Basvuru.Firma.FirmaAdi} – {e.DosyaAdi}: {e.RedNedeni}", $"/Ogrenci/Basvuru/Detay/{e.BasvuruID}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"Dekont {(onay ? "onaylandı" : "reddedildi")}.";
        return RedirectToAction(nameof(Dekontlar));
    }

    private Task<StajBasvurusu?> BasvuruAsync(int id) =>
        db.StajBasvurulari.Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici).Include(b => b.Firma)
            .FirstOrDefaultAsync(b => b.BasvuruID == id);
}
