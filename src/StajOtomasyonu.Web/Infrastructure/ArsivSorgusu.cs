using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Infrastructure;

// Staj arşivi. Ayrı bir tabloya kopyalama yapılmaz: komisyon sonucu ilan ettiğinde (Başarılı / Başarısız) ya da staj
// iptal edildiğinde staj dosyası kendiliğinden arşive geçer. Kayıtlar silinmez; 10 yıl önceki stajlar da belgeleriyle erişilebilir.
public static class ArsivSorgusu
{
    public static readonly BasvuruDurumu[] ArsivDurumlari = [BasvuruDurumu.Basarili, BasvuruDurumu.Basarisiz, BasvuruDurumu.IptalEdildi];

    public static bool ArsivdeMi(BasvuruDurumu durum) => ArsivDurumlari.Contains(durum);

    public static IQueryable<StajBasvurusu> Arsiv(this IQueryable<StajBasvurusu> q) =>
        q.Where(b => ArsivDurumlari.Contains(b.Durum));

    public static IQueryable<StajBasvurusu> Filtrele(this IQueryable<StajBasvurusu> q, ArsivFiltre f)
    {
        q = q.Arsiv();
        if (!string.IsNullOrWhiteSpace(f.Yil)) q = q.Where(b => b.Donem.AkademikYil == f.Yil);
        if (!string.IsNullOrWhiteSpace(f.Sehir)) q = q.Where(b => b.Firma.Sehir == f.Sehir);
        if (f.FirmaID is int firma) q = q.Where(b => b.FirmaID == firma);
        if (f.KurumTuru is KurumTuru tur) q = q.Where(b => b.Firma.KurumTuru == tur);
        if (f.Sonuc is BasvuruDurumu sonuc) q = q.Where(b => b.Durum == sonuc);
        if (!string.IsNullOrWhiteSpace(f.Ogrenci))
        {
            var a = f.Ogrenci.Trim();
            q = q.Where(b => (b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad).Contains(a) || b.Ogrenci.OgrenciNo.Contains(a));
        }
        return q;
    }

    public static Task<List<ArsivSatiri>> SatirlarAsync(StajDbContext db, ArsivFiltre f) =>
        db.StajBasvurulari.Filtrele(f)
            .OrderByDescending(b => b.Donem.AkademikYil).ThenBy(b => b.Ogrenci.OgrenciNo).ThenBy(b => b.StajAsamasi)
            .Select(b => new ArsivSatiri(
                b.BasvuruID, b.Donem.AkademikYil,
                b.Donem.AkademikYil + " " + (b.Donem.DonemTipi == DonemTipi.Yaz ? "Yaz" : b.Donem.DonemTipi == DonemTipi.Guz ? "Güz" : "Bahar"),
                b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad, b.Ogrenci.OgrenciNo, b.Ogrenci.MezunMu,
                b.Firma.FirmaAdi, b.Firma.Sehir, b.Firma.KurumTuru, b.StajAsamasi,
                b.BaslangicTarihi, b.BitisTarihi, b.Durum, b.KabulEdilenGunSayisi,
                b.SonucIlanTarihi ?? b.IptalTarihi, b.Evraklar.Count))
            .AsNoTracking().ToListAsync();

    public static async Task<ArsivViewModel> HazirlaAsync(StajDbContext db, ArsivFiltre f, string alan)
    {
        var satirlar = await SatirlarAsync(db, f);
        var vm = new ArsivViewModel
        {
            Filtre = f, Alan = alan,
            Yillar = satirlar.GroupBy(s => s.AkademikYil).OrderByDescending(g => g.Key).Select(g => new ArsivYili(g.Key, g.ToList())).ToList()
        };

        var tr = StringComparer.Create(System.Globalization.CultureInfo.GetCultureInfo("tr-TR"), ignoreCase: false);
        var arsiv = db.StajBasvurulari.Arsiv();
        vm.TumYillar = await arsiv.Select(b => b.Donem.AkademikYil).Distinct().OrderByDescending(y => y).ToListAsync();
        var firmalar = await arsiv.Select(b => new { b.FirmaID, b.Firma.FirmaAdi, b.Firma.Sehir }).Distinct().ToListAsync();
        vm.Sehirler = firmalar.Select(x => x.Sehir).Distinct().Order(tr).ToList();
        vm.Firmalar = firmalar.OrderBy(x => x.FirmaAdi, tr)
            .Select(x => new SelectListItem(x.FirmaAdi, x.FirmaID.ToString(), x.FirmaID == f.FirmaID)).ToList();
        return vm;
    }

    public static byte[] Excel(IEnumerable<ArsivSatiri> satirlar)
    {
        var x = new ExcelTablosu("Staj Arşivi")
            .Aciklama($"Staj Arşivi - {DateTime.Now:dd.MM.yyyy}")
            .Basliklar("Akademik Yıl", "Dönem", "Öğrenci No", "Ad Soyad", "Mezun", "Kurum", "Kurum Türü", "Şehir", "Aşama",
                "Başlangıç", "Bitiş", "Sonuç", "Kabul Edilen Gün", "Belge Sayısı", "Arşive Alınma");
        foreach (var s in satirlar)
            x.Ekle(s.AkademikYil, s.Donem, s.OgrenciNo, s.OgrenciAdSoyad, s.MezunMu, s.FirmaAdi, s.KurumTuru.GorunenAd(), s.Sehir,
                s.StajAsamasi.GorunenAd(), s.BaslangicTarihi, s.BitisTarihi, s.Durum.GorunenAd(), s.KabulEdilenGun, s.EvrakSayisi, s.ArsivTarihi?.Date);
        return x.Olustur();
    }
}
