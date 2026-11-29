using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// Bildirimleri bağlama ekler; kaydetme (SaveChanges) işlemi çağıran tarafından yapılır.
public class BildirimServisi(StajDbContext db)
{
    public void Ekle(int kullaniciId, string baslik, string mesaj, string? link = null) =>
        db.Bildirimler.Add(new Bildirim { KullaniciID = kullaniciId, Baslik = baslik, Mesaj = mesaj, Link = link });

    public async Task RoleAsync(Rol rol, string baslik, string mesaj, string? link = null)
    {
        var idler = await db.Kullanicilar.Where(k => k.Rol == rol && k.AktifMi).Select(k => k.KullaniciID).ToListAsync();
        foreach (var id in idler)
            Ekle(id, baslik, mesaj, link);
    }

    public Task KomisyonaAsync(string baslik, string mesaj, string? link = null) => RoleAsync(Rol.Komisyon, baslik, mesaj, link);

    public async Task OgrenciyeAsync(int ogrenciId, string baslik, string mesaj, string? link = null)
    {
        var kullaniciId = await db.Ogrenciler.Where(o => o.OgrenciID == ogrenciId).Select(o => o.KullaniciID).FirstAsync();
        Ekle(kullaniciId, baslik, mesaj, link);
    }

    public async Task SorumluyaAsync(int? sorumluId, string baslik, string mesaj, string? link = null)
    {
        if (sorumluId is null) return;
        var kullaniciId = await db.IsyeriSorumlulari.Where(s => s.SorumluID == sorumluId).Select(s => s.KullaniciID).FirstAsync();
        Ekle(kullaniciId, baslik, mesaj, link);
    }
}
