using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Data;

// Sunum için örnek işlem geçmişi. İşlem geçmişi yalnızca özellik eklendikten sonraki işlemleri kaydettiği için
// demo stajlarının veritabanındaki gerçek tarihlerinden (başvuru, evrak, karar, defter onayı, SGK) kayıtlar üretilir.
// Yalnızca tablo boşken bir kez çalışır; örnek kayıtların Kaynak alanı "Demo"dur.
public static class DemoIslemGecmisi
{
    public const string Kaynak = "Demo";

    public static async Task EkleAsync(StajDbContext db)
    {
        if (await db.IslemKayitlari.AnyAsync()) return;

        var basvurular = await db.StajBasvurulari.AsNoTracking().AsSplitQuery()
            .Where(b => b.Durum != BasvuruDurumu.Taslak)
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.Donem)
            .Include(b => b.Sorumlu).ThenInclude(s => s!.Kullanici)
            .Include(b => b.SgkGirisYapan).Include(b => b.SgkCikisYapan)
            .Include(b => b.Kararlar).ThenInclude(k => k.Uye).ThenInclude(u => u.Kullanici)
            .Include(b => b.Evraklar)
            .Include(b => b.DefterGunleri)
            .ToListAsync();
        var komisyon = await db.KomisyonUyeleri.AsNoTracking().Include(u => u.Kullanici).OrderBy(u => u.UyeID).Select(u => u.Kullanici).FirstOrDefaultAsync();

        var simdi = DateTime.Now;
        var kayitlar = new List<IslemKaydi>();

        void Ekle(Kullanici? k, DateTime? tarih, string islem, StajBasvurusu? b = null, string? kaynak = null)
        {
            if (k is null || tarih is not DateTime t || t > simdi) return;
            kayitlar.Add(new IslemKaydi
            {
                Tarih = t, KullaniciID = k.KullaniciID, AdSoyad = k.AdSoyad, Eposta = k.Email, Rol = k.Rol, IpAdresi = Ip(k),
                Islem = islem, BasvuruID = b?.BasvuruID,
                Hedef = b is null ? null : $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) · {b.StajAsamasi.GorunenAd()} · {b.Donem.AkademikYil}",
                Kaynak = kaynak ?? Kaynak
            });
        }

        foreach (var b in basvurular)
        {
            var ogr = b.Ogrenci.Kullanici;
            var sorumlu = b.Sorumlu?.Kullanici;

            Ekle(ogr, b.OlusturmaTarihi, "Staj başvurusu oluşturuldu (taslak)", b);
            foreach (var e in b.Evraklar)
            {
                Ekle(ogr, e.YuklenmeTarihi, "Evrak yüklendi", b);
                if (e.Durum is EvrakDurumu.Onaylandi or EvrakDurumu.Reddedildi)
                    Ekle(komisyon, e.IncelemeTarihi, e.Durum == EvrakDurumu.Onaylandi ? "Evrak onaylandı" : "Evrak reddedildi", b);
            }
            Ekle(ogr, b.GonderimTarihi, "Başvuru komisyona gönderildi", b);

            foreach (var k in b.Kararlar.OrderBy(k => k.KararTarihi))
                Ekle(k.Uye.Kullanici, k.KararTarihi, k.KararAsamasi switch
                {
                    KararAsamasi.BasvuruOnayi => $"Başvuru kararı verildi: {k.Sonuc.GorunenAd()}",
                    KararAsamasi.FinalDegerlendirme => $"Staj değerlendirme kararı verildi: {k.Sonuc.GorunenAd()}",
                    _ => $"İtiraz sonucu verildi: {k.Sonuc.GorunenAd()}"
                }, b);

            Ekle(b.SgkGirisYapan, b.SgkGirisKayitTarihi, "SGK işe giriş kaydedildi", b);
            Ekle(b.SgkCikisYapan, b.SgkCikisKayitTarihi, "SGK işten ayrılış kaydedildi", b);

            foreach (var g in b.DefterGunleri.OrderBy(g => g.GunNo))
            {
                Ekle(ogr, g.OlusturmaTarihi, "Defter günü kaydedildi", b);
                if (g.SorumluOnayi == GunOnayDurumu.Onaylandi)
                    Ekle(sorumlu, g.OnayTarihi, $"Defter günü onaylandı (e-imza): {g.DevamDurumu.GorunenAd()}", b);
            }
            Ekle(ogr, b.IptalTarihi, "Staj iptal edildi", b);
        }

        // Her kişinin işlem yaptığı her gün için, ilk işlemden birkaç dakika önce oturum açma kaydı
        var girisler = kayitlar.Where(k => k.KullaniciID is not null)
            .GroupBy(k => (k.KullaniciID, k.Tarih.Date))
            .Select(g => g.MinBy(k => k.Tarih)!)
            .Select(ilk => new IslemKaydi
            {
                Tarih = ilk.Tarih.AddMinutes(-3 - (ilk.KullaniciID ?? 0) % 5), KullaniciID = ilk.KullaniciID, AdSoyad = ilk.AdSoyad,
                Eposta = ilk.Eposta, Rol = ilk.Rol, IpAdresi = ilk.IpAdresi, Islem = "Giriş yapıldı", Kaynak = Kaynak
            }).ToList();
        kayitlar.AddRange(girisler);

        // Güvenlik açısından örnek hatalı giriş denemeleri (son günlerden)
        var merve = basvurular.Select(b => b.Ogrenci.Kullanici).FirstOrDefault(k => k.Email.StartsWith("233301047"));
        if (merve is not null)
            kayitlar.Add(new IslemKaydi
            {
                Tarih = simdi.Date.AddDays(-2).AddHours(9).AddMinutes(12), KullaniciID = merve.KullaniciID, AdSoyad = merve.AdSoyad, Eposta = merve.Email,
                Rol = merve.Rol, IpAdresi = Ip(merve), Islem = "Hatalı giriş denemesi (şifre hatalı)", Basarili = false, Kaynak = Kaynak
            });
        kayitlar.Add(new IslemKaydi
        {
            Tarih = simdi.Date.AddDays(-1).AddHours(3).AddMinutes(41), AdSoyad = Services.IslemGunlugu.Ziyaretci, Eposta = "admin@selcuk.edu.tr",
            IpAdresi = "203.0.113.57", Islem = "Hatalı giriş denemesi (kayıtlı olmayan e-posta)", Basarili = false, Kaynak = Kaynak
        });

        db.IslemKayitlari.AddRange(kayitlar.OrderBy(k => k.Tarih));
        await db.SaveChangesAsync();
    }

    // Her kişiye sabit, rolüne uygun bir örnek IP adresi (kampüs ağı / iş yeri / ev)
    private static string Ip(Kullanici k)
    {
        var n = k.KullaniciID;
        return k.Rol switch
        {
            Rol.Ogrenci => $"176.{88 + n % 7}.{(n * 37) % 250 + 1}.{(n * 91) % 250 + 2}",
            Rol.IsyeriSorumlusu => $"85.105.{(n * 13) % 250 + 1}.{(n * 29) % 250 + 3}",
            _ => $"193.140.{(n * 7) % 30 + 40}.{(n * 17) % 250 + 5}"   // üniversite ağı
        };
    }
}
