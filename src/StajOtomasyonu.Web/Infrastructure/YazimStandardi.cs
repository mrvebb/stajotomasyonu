using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Infrastructure;

// Yazım standardı: yeni kayıtlar kaydedilirken düzeltilir; bu sınıf mevcut kayıtları açılışta bir kez uyumlu hale getirir.
// Kişi adları "Ahmet Yılmaz" biçimine getirilir (KPTO / Bölüm Başkanlığı birim hesapları hariç);
// kurum adlarında yalnızca fazla boşluklar temizlenir (A.Ş., IBM gibi yazımlar korunur).
public static class YazimStandardi
{
    public static async Task UygulaAsync(StajDbContext db)
    {
        var kullanicilar = await db.Kullanicilar.ToListAsync();
        foreach (var k in kullanicilar.Where(k => Dogrulama.KisiRoluMu(k.Rol)))
        {
            var ad = Dogrulama.AdDuzelt(k.Ad);
            var soyad = Dogrulama.AdDuzelt(k.Soyad);
            if (ad != k.Ad) k.Ad = ad;
            if (soyad != k.Soyad) k.Soyad = soyad;
        }

        var firmalar = await db.Firmalar.ToListAsync();
        foreach (var f in firmalar)
        {
            var ad = Dogrulama.BosluklariSadelestir(f.FirmaAdi);
            if (ad != f.FirmaAdi) f.FirmaAdi = ad;
        }

        // Duyurularda TDK yazımı: "İşyeri" -> "İş yeri"
        var duyurular = await db.Duyurular.Where(d => d.Baslik.Contains("şyer") || d.Icerik.Contains("şyer")).ToListAsync();
        foreach (var d in duyurular)
        {
            d.Baslik = IsYeriYaz(d.Baslik);
            d.Icerik = IsYeriYaz(d.Icerik);
        }

        await db.SaveChangesAsync();
    }

    private static string IsYeriYaz(string metin) =>
        metin.Replace("İşyer", "İş yer").Replace("işyer", "iş yer");
}
