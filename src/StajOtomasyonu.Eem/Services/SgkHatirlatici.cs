using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// Birkaç saatte bir çalışır: girişi yaklaşan/geciken ve çıkışı yapılacak stajlar için KPTO'ya bildirim gönderir.
// Aynı staj için en fazla günde bir hatırlatma gider.
public class SgkHatirlatici(IServiceScopeFactory kapsamlar, ILogger<SgkHatirlatici> log) : BackgroundService
{
    private static readonly TimeSpan Aralik = TimeSpan.FromHours(6);

    protected override async Task ExecuteAsync(CancellationToken iptal)
    {
        // Uygulama açılışında migration ve demo verisi yüklensin diye biraz beklenir
        await Task.Delay(TimeSpan.FromMinutes(1), iptal);
        while (!iptal.IsCancellationRequested)
        {
            try
            {
                await using var kapsam = kapsamlar.CreateAsyncScope();
                var adet = await CalistirAsync(kapsam.ServiceProvider.GetRequiredService<StajDbContext>(),
                    kapsam.ServiceProvider.GetRequiredService<AyarServisi>(), kapsam.ServiceProvider.GetRequiredService<BildirimServisi>(),
                    DateOnly.FromDateTime(DateTime.Today));
                if (adet > 0) log.LogInformation("SGK hatırlatması: {Adet} bildirim gönderildi", adet);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogError(ex, "SGK hatırlatmaları gönderilemedi");
            }
            await Task.Delay(Aralik, iptal);
        }
    }

    public static async Task<int> CalistirAsync(StajDbContext db, AyarServisi ayarServisi, BildirimServisi bildirim, DateOnly bugun)
    {
        var ayar = await ayarServisi.GetirAsync();
        var girisDurumlari = SgkKurallari.GirisGerekenDurumlar;
        var adaylar = await db.StajBasvurulari.Include(b => b.Firma).Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Where(b => !b.Firma.YurtDisiMi && b.SgkCikisTarihi == null
                        && ((b.SgkGirisTarihi == null && girisDurumlari.Contains(b.Durum)) || b.SgkGirisTarihi != null))
            .AsNoTracking().ToListAsync();

        var gonderilen = 0;
        var esik = DateTime.Now.AddHours(-20);
        foreach (var b in adaylar)
        {
            string baslik, mesaj, link;
            var ogrenci = $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})";
            if (SgkKurallari.GirisBekliyorMu(b))
            {
                var son = SgkKurallari.GirisSonGunu(b);
                var aciliyet = SgkKurallari.Aciliyet(son, bugun, ayar.SgkHatirlatmaGun);
                if (aciliyet == SgkAciliyet.Normal) continue;
                baslik = aciliyet == SgkAciliyet.Gecikti ? "SGK işe giriş gecikti" : "SGK işe giriş yaklaşıyor";
                mesaj = $"{ogrenci} stajına {b.BaslangicTarihi:dd.MM.yyyy} tarihinde başlıyor; SGK işe giriş bildirgesi henüz işlenmedi.";
                link = $"/Kpto/Panel?sekme=giris&vurgu={b.BasvuruID}";
            }
            else if (SgkKurallari.CikisYapilabilirMi(b, bugun))
            {
                var son = SgkKurallari.CikisSonGunu(b, ayar.SgkCikisSuresiGun);
                if (SgkKurallari.Aciliyet(son, bugun, 3) == SgkAciliyet.Normal) continue;
                baslik = "SGK işten ayrılış yapılacak";
                mesaj = $"{ogrenci} stajı {SgkKurallari.OnerilenCikisTarihi(b):dd.MM.yyyy} tarihinde sona erdi; işten ayrılış bildirgesi için son gün {son:dd.MM.yyyy}.";
                link = $"/Kpto/Panel?sekme=cikis&vurgu={b.BasvuruID}";
            }
            else continue;

            if (await db.Bildirimler.AnyAsync(x => x.Link == link && x.Tarih > esik)) continue;
            await bildirim.RoleAsync(Rol.Kpto, baslik, mesaj, link);
            gonderilen++;
        }
        await db.SaveChangesAsync();
        return gonderilen;
    }
}
