using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Services;

// Bölüm başkanlığı ve akreditasyon (MÜDEK) raporları için staj istatistikleri ve mezuniyet kontrolü
public class IstatistikServisi(StajDbContext db, AyarServisi ayarServisi)
{
    // Komisyon onayından sonraki durumlar: öğrenci firmada staj yapmış / yapıyor sayılır
    public static readonly BasvuruDurumu[] StajaBaslamis =
    [
        BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor, BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede,
        BasvuruDurumu.DuzeltmeIstendi, BasvuruDurumu.Basarili, BasvuruDurumu.Basarisiz
    ];

    // Başvuru durumlarından başarı özeti (bölüm başkanı raporlarında da kullanılır)
    public static BasariSatiri Ozet(string ad, IEnumerable<BasvuruDurumu> durumlar)
    {
        var l = durumlar.ToList();
        return new BasariSatiri(ad, l.Count,
            l.Count(d => Durumlar.Sonuclanmis.Contains(d)),
            l.Count(d => d == BasvuruDurumu.Basarili),
            l.Count(d => d == BasvuruDurumu.Basarisiz));
    }

    public async Task<IstatistikViewModel> IstatistikAsync(string? yil)
    {
        var q = db.StajBasvurulari.Where(b => b.Durum != BasvuruDurumu.Taslak);
        if (!string.IsNullOrWhiteSpace(yil)) q = q.Where(b => b.Donem.AkademikYil == yil);

        var kayitlar = await q.Select(b => new
        {
            b.Durum, b.OgrenciID, b.FirmaID, b.Firma.FirmaAdi, b.Firma.Sehir, b.Firma.Ulke, b.Firma.YurtDisiMi, b.Firma.FaaliyetAlani,
            b.Donem.AkademikYil, b.Donem.DonemTipi, b.Donem.BaslangicTarihi
        }).AsNoTracking().ToListAsync();

        var stajlar = kayitlar.Where(k => StajaBaslamis.Contains(k.Durum)).ToList();
        string SehirAdi(string sehir, string ulke, bool yurtDisi) => yurtDisi ? $"{sehir} ({ulke})" : sehir;

        return new IstatistikViewModel
        {
            Yil = yil,
            Yillar = Infrastructure.AkademikYillar.Tamamla(await db.AkademikDonemler.Select(d => d.AkademikYil).Distinct().ToListAsync()),
            Genel = Ozet("Genel", kayitlar.Select(k => k.Durum)),
            StajyerSayisi = stajlar.Select(s => s.OgrenciID).Distinct().Count(),
            FirmaSayisi = stajlar.Select(s => s.FirmaID).Distinct().Count(),
            SehirSayisi = stajlar.Select(s => SehirAdi(s.Sehir, s.Ulke, s.YurtDisiMi)).Distinct().Count(),

            Donemler = kayitlar
                .GroupBy(k => new { k.AkademikYil, k.DonemTipi })
                .OrderByDescending(g => g.Min(k => k.BaslangicTarihi))
                .Select(g => Ozet($"{g.Key.AkademikYil} {g.Key.DonemTipi.GorunenAd()}", g.Select(k => k.Durum)))
                .ToList(),

            Firmalar = stajlar
                .GroupBy(s => new { s.FirmaID, s.FirmaAdi, s.Sehir })
                .Select(g => new SayimSatiri(g.Key.FirmaAdi, g.Count(), $"{g.Key.Sehir} · {g.Count(s => s.Durum == BasvuruDurumu.Basarili)} başarılı"))
                .OrderByDescending(s => s.Sayi).ThenBy(s => s.Ad)
                .Take(10)
                .ToList(),

            Sehirler = stajlar
                .GroupBy(s => SehirAdi(s.Sehir, s.Ulke, s.YurtDisiMi))
                .Select(g => new SayimSatiri(g.Key, g.Count(), $"{g.Select(s => s.FirmaID).Distinct().Count()} kurum"))
                .OrderByDescending(s => s.Sayi).ThenBy(s => s.Ad)
                .ToList(),

            FaaliyetAlanlari = stajlar
                .GroupBy(s => s.FaaliyetAlani)
                .Select(g => new SayimSatiri(g.Key.GorunenAd(), g.Count()))
                .OrderByDescending(s => s.Sayi)
                .ToList(),
        };
    }

    public async Task<MezuniyetViewModel> MezuniyetAsync(string? arama, string? filtre, byte? sinif)
    {
        var ayar = await ayarServisi.GetirAsync();
        var q = db.Ogrenciler.AsQueryable();
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(o => (o.Kullanici.Ad + " " + o.Kullanici.Soyad).Contains(a) || o.OgrenciNo.Contains(a));
        }
        if (sinif is byte s) q = q.Where(o => o.Sinif == s);

        var ogrenciler = await q.Select(o => new
        {
            o.OgrenciID, AdSoyad = o.Kullanici.Ad + " " + o.Kullanici.Soyad, o.OgrenciNo, o.Sinif, o.TamamlananYariyil,
            Stajlar = o.Basvurular.Select(b => new StajKaydi(b.StajAsamasi, b.Durum, b.KabulEdilenGunSayisi, b.ToplamIsGunu, b.OlusturmaTarihi)).ToList()
        }).OrderBy(o => o.OgrenciNo).AsNoTracking().ToListAsync();

        var satirlar = ogrenciler
            .Select(o => new MezuniyetSatiri(o.OgrenciID, o.AdSoyad, o.OgrenciNo, o.Sinif, o.TamamlananYariyil, MezuniyetHesaplayici.Hesapla(o.Stajlar, ayar)))
            .ToList();
        var vm = new MezuniyetViewModel
        {
            Arama = arama, Filtre = filtre, Sinif = sinif, Staj1Gun = ayar.Staj1Gun, Staj2Gun = ayar.Staj2Gun,
            ToplamOgrenci = satirlar.Count, UygunSayisi = satirlar.Count(x => x.Durum.UygunMu)
        };
        vm.Satirlar = filtre switch
        {
            "uygun" => satirlar.Where(x => x.Durum.UygunMu).ToList(),
            "eksik" => satirlar.Where(x => !x.Durum.UygunMu).ToList(),
            _ => satirlar
        };
        return vm;
    }

    // ---- Excel (.xlsx) ----

    public static byte[] MezuniyetExcel(MezuniyetViewModel vm)
    {
        var x = new ExcelTablosu("Mezuniyet Kontrolü").Basliklar("Öğrenci No", "Ad Soyad", "Sınıf", "Staj 1 Durumu", "Staj 1 Kabul Gün", "Staj 1 Tamam",
            "Staj 2 Durumu", "Staj 2 Kabul Gün", "Staj 2 Tamam", "Toplam Kabul Gün", "Mezuniyet İçin Staj");
        foreach (var s in vm.Satirlar)
        {
            var d = s.Durum;
            x.Ekle(s.OgrenciNo, s.AdSoyad, s.Sinif,
                d.Staj1.SonDurum?.GorunenAd() ?? "Yok", d.Staj1.KabulEdilenGun, d.Staj1.Tamamlandi,
                d.Staj2.SonDurum?.GorunenAd() ?? "Yok", d.Staj2.KabulEdilenGun, d.Staj2.Tamamlandi,
                d.ToplamKabulGun, d.UygunMu ? "Tamamlandı" : "Eksik");
        }
        return x.Olustur();
    }

    public static byte[] IstatistikExcel(IstatistikViewModel vm)
    {
        var x = new ExcelTablosu("Staj İstatistikleri")
            .Aciklama($"Staj İstatistikleri - {(string.IsNullOrEmpty(vm.Yil) ? "Tüm yıllar" : vm.Yil)} - {DateTime.Now:dd.MM.yyyy}")
            .BosSatir()
            .Basliklar("Dönem", "Başvuru", "Sonuçlanan", "Başarılı", "Başarısız", "Başarı Oranı (%)");
        foreach (var d in vm.Donemler)
            x.Ekle(d.Ad, d.Toplam, d.Sonuclanan, d.Basarili, d.Basarisiz, d.BasariOrani);
        var g = vm.Genel;
        x.KalinEkle("Toplam", g.Toplam, g.Sonuclanan, g.Basarili, g.Basarisiz, g.BasariOrani);

        x.BosSatir().Basliklar("En Çok Stajyer Alan Kurumlar", "Stajyer Sayısı", "Bilgi");
        foreach (var f in vm.Firmalar) x.Ekle(f.Ad, f.Sayi, f.Aciklama);
        x.BosSatir().Basliklar("Şehir", "Stajyer Sayısı", "Kurum Sayısı");
        foreach (var s in vm.Sehirler) x.Ekle(s.Ad, s.Sayi, s.Aciklama);
        x.BosSatir().Basliklar("Faaliyet Alanı", "Stajyer Sayısı");
        foreach (var a in vm.FaaliyetAlanlari) x.Ekle(a.Ad, a.Sayi);
        return x.Olustur();
    }
}
