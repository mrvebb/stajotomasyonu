using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Infrastructure;

// Komisyonun "Yıllara Göre Takip" ve "Tüm Başvurular" listesinde ortak kullanılan sorgular
public static class TakipSorgusu
{
    public static IQueryable<StajBasvurusu> Filtrele(this IQueryable<StajBasvurusu> q, TakipFiltre f)
    {
        q = q.Where(b => b.Durum != BasvuruDurumu.Taslak);
        if (!string.IsNullOrWhiteSpace(f.Yil)) q = q.Where(b => b.Donem.AkademikYil == f.Yil);
        if (f.DonemID is int donem) q = q.Where(b => b.DonemID == donem);
        if (f.Durum is BasvuruDurumu durum) q = q.Where(b => b.Durum == durum);
        if (f.Asama is StajAsamasi asama) q = q.Where(b => b.StajAsamasi == asama);
        if (!string.IsNullOrWhiteSpace(f.Sehir)) q = q.Where(b => b.Firma.Sehir == f.Sehir);
        if (f.FirmaID is int firma) q = q.Where(b => b.FirmaID == firma);
        if (f.KurumTuru is KurumTuru tur) q = q.Where(b => b.Firma.KurumTuru == tur);
        if (!string.IsNullOrWhiteSpace(f.Arama))
        {
            var a = f.Arama.Trim();
            q = q.Where(b => (b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad).Contains(a)
                             || b.Ogrenci.OgrenciNo.Contains(a) || b.Firma.FirmaAdi.Contains(a));
        }
        return q;
    }

    // Seçilen dönem seçilen akademik yıla ait değilse (ör. 2023-2024 + 2026-2027 Yaz) dönem seçimi bırakılır
    public static async Task DonemiYilaUydurAsync(StajDbContext db, TakipFiltre f)
    {
        if (f.DonemID is not int donem || string.IsNullOrWhiteSpace(f.Yil)) return;
        if (!await db.AkademikDonemler.AnyAsync(d => d.DonemID == donem && d.AkademikYil == f.Yil)) f.DonemID = null;
    }

    // Şehir ve kurum filtre seçenekleri: 81 il (+ yurt dışı) ve başvurusu olan kurumlar
    public static async Task<(List<string> Sehirler, List<SelectListItem> Firmalar)> SehirVeKurumSecenekleriAsync(StajDbContext db, int? seciliFirma)
    {
        var tr = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: false);
        var stajFirmalari = await db.Firmalar.Where(x => x.Basvurular.Any(b => b.Durum != BasvuruDurumu.Taslak))
            .Select(x => new { x.FirmaID, x.FirmaAdi, x.Sehir }).ToListAsync();
        var sehirler = Iller.FiltreListesi(stajFirmalari.Select(x => x.Sehir));
        var firmalar = stajFirmalari.OrderBy(x => x.FirmaAdi, tr)
            .Select(x => new SelectListItem(x.FirmaAdi, x.FirmaID.ToString(), x.FirmaID == seciliFirma)).ToList();
        return (sehirler, firmalar);
    }

    public static async Task<TakipViewModel> HazirlaAsync(StajDbContext db, TakipFiltre f, int gerekenToplamGun)
    {
        await DonemiYilaUydurAsync(db, f);
        var vm = new TakipViewModel { Filtre = f, GerekenToplamGun = gerekenToplamGun };

        vm.Basvurular = await db.StajBasvurulari.Filtrele(f)
            .OrderByDescending(b => b.BaslangicTarihi)
            .SatiraDonustur()
            .ToListAsync();

        vm.Yillar = AkademikYillar.Tamamla(await db.AkademikDonemler.Select(d => d.AkademikYil).Distinct().ToListAsync());
        var donemler = await db.AkademikDonemler.OrderByDescending(d => d.BaslangicTarihi).AsNoTracking().ToListAsync();
        // Dönemler akademik yıla göre gruplanır; seçilen yıla ait olmayanları sayfadaki betik gizler
        var gruplar = donemler.Select(d => d.AkademikYil).Distinct().ToDictionary(y => y, y => new SelectListGroup { Name = y });
        vm.Donemler = donemler.Select(d => new SelectListItem($"{d.AkademikYil} {d.DonemTipi.GorunenAd()}", d.DonemID.ToString(), d.DonemID == f.DonemID) { Group = gruplar[d.AkademikYil] }).ToList();

        (vm.Sehirler, vm.Firmalar) = await SehirVeKurumSecenekleriAsync(db, f.FirmaID);

        // Akademik yıllara göre özet
        var hepsi = await db.StajBasvurulari.Where(b => b.Durum != BasvuruDurumu.Taslak)
            .Select(b => new { b.Donem.AkademikYil, b.Durum, b.KabulEdilenGunSayisi })
            .ToListAsync();
        vm.YilOzetleri = hepsi.GroupBy(x => x.AkademikYil).OrderByDescending(g => g.Key)
            .Select(g => new YilOzeti(
                g.Key,
                g.Count(),
                g.Count(x => x.Durum is BasvuruDurumu.Gonderildi or BasvuruDurumu.EvrakEksik or BasvuruDurumu.RaporTeslimEdildi or BasvuruDurumu.Degerlendirmede or BasvuruDurumu.DuzeltmeIstendi),
                g.Count(x => x.Durum is BasvuruDurumu.KomisyonOnayladi or BasvuruDurumu.DevamEdiyor),
                g.Count(x => x.Durum == BasvuruDurumu.Basarili),
                g.Count(x => x.Durum is BasvuruDurumu.Basarisiz or BasvuruDurumu.Reddedildi),
                g.Count(x => x.Durum == BasvuruDurumu.IptalEdildi),
                g.Sum(x => x.KabulEdilenGunSayisi ?? 0)))
            .ToList();

        // Öğrenci bazında staj tamamlama durumu (mezuniyet için 40 gün)
        var ogrenciler = await db.Ogrenciler
            .Select(o => new
            {
                AdSoyad = o.Kullanici.Ad + " " + o.Kullanici.Soyad, o.OgrenciNo, o.Sinif,
                Stajlar = o.Basvurular.Where(b => b.Durum != BasvuruDurumu.Taslak)
                    .Select(b => new { b.StajAsamasi, b.Durum, b.KabulEdilenGunSayisi, b.OlusturmaTarihi }).ToList()
            })
            .OrderBy(o => o.OgrenciNo)
            .ToListAsync();
        vm.Ogrenciler = ogrenciler.Select(o => new OgrenciStajOzeti(
            o.AdSoyad, o.OgrenciNo, o.Sinif,
            o.Stajlar.Where(s => s.StajAsamasi == StajAsamasi.Staj1).OrderByDescending(s => s.OlusturmaTarihi).Select(s => (BasvuruDurumu?)s.Durum).FirstOrDefault(),
            o.Stajlar.Where(s => s.StajAsamasi == StajAsamasi.Staj2).OrderByDescending(s => s.OlusturmaTarihi).Select(s => (BasvuruDurumu?)s.Durum).FirstOrDefault(),
            o.Stajlar.Sum(s => s.KabulEdilenGunSayisi ?? 0))).ToList();

        return vm;
    }

    // Staj listesinin Excel (.xlsx) dosyası
    public static byte[] Excel(IEnumerable<BasvuruSatiri> satirlar)
    {
        var x = new ExcelTablosu("Stajlar").Basliklar("Öğrenci No", "Ad Soyad", "Kurum", "Aşama", "Dönem", "Başlangıç", "Bitiş", "Durum");
        foreach (var b in satirlar)
            x.Ekle(b.OgrenciNo, b.OgrenciAdSoyad, b.FirmaAdi, b.StajAsamasi.GorunenAd(), b.Donem, b.BaslangicTarihi, b.BitisTarihi, b.Durum.GorunenAd());
        return x.Olustur();
    }

    // Komisyonun başarılı bulduğu stajlar (yıl/dönem/aşama/arama filtresine göre). Durum filtresi yok sayılır.
    public static async Task<List<StajBasvurusu>> BasarililarAsync(StajDbContext db, TakipFiltre f)
    {
        await DonemiYilaUydurAsync(db, f);
        return await db.StajBasvurulari.Filtrele(new TakipFiltre { Yil = f.Yil, DonemID = f.DonemID, Asama = f.Asama, Arama = f.Arama, Sehir = f.Sehir, FirmaID = f.FirmaID, KurumTuru = f.KurumTuru, Durum = BasvuruDurumu.Basarili })
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.Firma).Include(b => b.Donem)
            .Include(b => b.Sorumlu).ThenInclude(s => s!.Kullanici)
            .OrderBy(b => b.Donem.AkademikYil).ThenBy(b => b.Ogrenci.OgrenciNo).ThenBy(b => b.StajAsamasi)
            .AsNoTracking().ToListAsync();
    }

    // Başarılı stajlar listesi: öğrenci işleri / mezuniyet ve bölüm arşivi için
    public static byte[] BasariliExcel(IEnumerable<StajBasvurusu> stajlar)
    {
        var x = new ExcelTablosu("Başarılı Stajlar").Basliklar("Öğrenci No", "Ad Soyad", "T.C. Kimlik No", "Sınıf", "Aşama", "Staj Türü", "Dönem", "Kurum", "Şehir",
            "Departman", "İş Yeri Sorumlusu", "Başlangıç", "Bitiş", "Kabul Edilen Gün", "İzinli Gün", "Sonuç Tarihi");
        foreach (var b in stajlar)
            x.Ekle(b.Ogrenci.OgrenciNo, b.Ogrenci.Kullanici.AdSoyad, b.Ogrenci.TCKN, b.Ogrenci.Sinif,
                b.StajAsamasi.GorunenAd(), b.StajTuru.GorunenAd(), $"{b.Donem.AkademikYil} {b.Donem.DonemTipi.GorunenAd()}",
                b.Firma.FirmaAdi, b.Firma.Sehir, b.Departman, b.Sorumlu?.Kullanici.AdSoyad,
                b.BaslangicTarihi, b.BitisTarihi, b.KabulEdilenGunSayisi ?? b.ToplamIsGunu, b.IzinGunSayisi, b.SonucIlanTarihi?.Date);
        return x.Olustur();
    }
}
