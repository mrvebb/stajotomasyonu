using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Infrastructure;

// İşlem geçmişi sayfası (Komisyon ve Bölüm Başkanı): kayıtlar yalnızca okunur, silinemez ve değiştirilemez
public static class IslemGecmisiSorgusu
{
    public const int ExcelSiniri = 20000;

    public static IQueryable<IslemKaydi> Filtrele(this IQueryable<IslemKaydi> q, IslemGecmisiFiltre f)
    {
        if (!string.IsNullOrWhiteSpace(f.Kisi))
        {
            var k = f.Kisi.Trim();
            q = q.Where(x => x.AdSoyad.Contains(k) || (x.Eposta != null && x.Eposta.Contains(k)));
        }
        if (f.Rol is { } rol) q = q.Where(x => x.Rol == rol);
        if (!string.IsNullOrWhiteSpace(f.Islem)) { var i = f.Islem.Trim(); q = q.Where(x => x.Islem.Contains(i)); }
        if (!string.IsNullOrWhiteSpace(f.Hedef)) { var h = f.Hedef.Trim(); q = q.Where(x => x.Hedef != null && x.Hedef.Contains(h)); }
        if (f.Baslangic is DateOnly bas) { var t = bas.ToDateTime(TimeOnly.MinValue); q = q.Where(x => x.Tarih >= t); }
        if (f.Bitis is DateOnly bit) { var t = bit.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(x => x.Tarih < t); }
        if (!string.IsNullOrWhiteSpace(f.Ip)) { var ip = f.Ip.Trim(); q = q.Where(x => x.IpAdresi != null && x.IpAdresi.Contains(ip)); }
        if (f.SadeceBasarisiz) q = q.Where(x => !x.Basarili);
        return q;
    }

    public static async Task<IslemGecmisiViewModel> HazirlaAsync(StajDbContext db, IslemGecmisiFiltre f, string alan)
    {
        var q = db.IslemKayitlari.AsNoTracking().Filtrele(f);
        var vm = new IslemGecmisiViewModel { Filtre = f, Alan = alan, Toplam = await q.CountAsync() };
        f.Sayfa = Math.Clamp(f.Sayfa, 1, vm.SayfaSayisi);
        vm.Kayitlar = await q.OrderByDescending(x => x.Tarih).ThenByDescending(x => x.IslemKaydiID)
            .Skip((f.Sayfa - 1) * IslemGecmisiViewModel.SayfaBoyutu).Take(IslemGecmisiViewModel.SayfaBoyutu).ToListAsync();
        vm.IslemTurleri = await db.IslemKayitlari.Select(x => x.Islem).Distinct().OrderBy(x => x).Take(300).ToListAsync();
        return vm;
    }

    public static Task<List<IslemKaydi>> ExcelKayitlariAsync(StajDbContext db, IslemGecmisiFiltre f) =>
        db.IslemKayitlari.AsNoTracking().Filtrele(f).OrderByDescending(x => x.Tarih).ThenByDescending(x => x.IslemKaydiID)
            .Take(ExcelSiniri).ToListAsync();

    public static Task<List<IslemKaydi>> StajinGecmisiAsync(StajDbContext db, int basvuruId) =>
        db.IslemKayitlari.AsNoTracking().Where(x => x.BasvuruID == basvuruId)
            .OrderByDescending(x => x.Tarih).ThenByDescending(x => x.IslemKaydiID).ToListAsync();

    public static byte[] Excel(IEnumerable<IslemKaydi> kayitlar)
    {
        var x = new ExcelTablosu("İşlem Geçmişi")
            .Aciklama($"İşlem Geçmişi - {DateTime.Now:dd.MM.yyyy HH:mm}")
            .Basliklar("Tarih", "Saat", "Ad Soyad", "E-posta", "Rol", "IP Adresi", "İşlem", "İlgili Kayıt", "Sonuç");
        foreach (var k in kayitlar)
            x.Ekle(k.Tarih.Date, k.Tarih.ToString("HH:mm:ss"), k.AdSoyad, k.Eposta, k.Rol?.GorunenAd() ?? "Ziyaretçi", k.IpAdresi,
                k.Islem, k.Hedef, k.Basarili ? "Başarılı" : "Başarısız");
        return x.Olustur();
    }
}
