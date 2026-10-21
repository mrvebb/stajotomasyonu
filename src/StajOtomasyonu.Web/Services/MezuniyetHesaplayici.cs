using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// Bir öğrencinin bir stajının mezuniyet hesabı için gereken bilgileri
public record StajKaydi(StajAsamasi Asama, BasvuruDurumu Durum, int? KabulEdilenGun, int ToplamIsGunu, DateTime OlusturmaTarihi);

public record AsamaDurumu(StajAsamasi Asama, int KabulEdilenGun, int GerekenGun, BasvuruDurumu? SonDurum, bool Tamamlandi)
{
    public int EksikGun => Math.Max(0, GerekenGun - KabulEdilenGun);
}

public record MezuniyetDurumu(AsamaDurumu Staj1, AsamaDurumu Staj2)
{
    public int ToplamKabulGun => Staj1.KabulEdilenGun + Staj2.KabulEdilenGun;
    public int ToplamGerekenGun => Staj1.GerekenGun + Staj2.GerekenGun;
    public bool UygunMu => Staj1.Tamamlandi && Staj2.Tamamlandi;
}

// Mezuniyet için Staj 1 ve Staj 2'nin ayrı ayrı tamamlanmış olması gerekir (Bölüm Esasları 2-c: 20'şer iş günü).
// Bir aşamanın fazla günü diğerinin eksiğini kapatmaz.
public static class MezuniyetHesaplayici
{
    // Staj sonucu geçti/kaldı şeklindedir: başarılı stajın tüm iş günleri kabul edilir, diğerlerinin hiçbiri.
    public static int KabulEdilenGun(StajKaydi s) =>
        s.Durum == BasvuruDurumu.Basarili ? s.KabulEdilenGun ?? s.ToplamIsGunu : 0;

    // Aşama, o aşamada başarılı bir staj varsa tamamlanmış sayılır
    public static AsamaDurumu AsamaHesapla(IEnumerable<StajKaydi> stajlar, StajAsamasi asama, int gerekenGun)
    {
        var liste = stajlar.Where(s => s.Asama == asama && s.Durum != BasvuruDurumu.Taslak).ToList();
        var basarili = liste.Where(s => s.Durum == BasvuruDurumu.Basarili).ToList();
        var kabul = basarili.Count == 0 ? 0 : basarili.Max(KabulEdilenGun);
        var sonDurum = liste.OrderByDescending(s => s.OlusturmaTarihi).Select(s => (BasvuruDurumu?)s.Durum).FirstOrDefault();
        var tamamlandi = basarili.Count > 0;
        return new AsamaDurumu(asama, kabul, gerekenGun, sonDurum, tamamlandi);
    }

    public static MezuniyetDurumu Hesapla(IEnumerable<StajKaydi> stajlar, StajAyarlari ayar)
    {
        var liste = stajlar.ToList();
        return new MezuniyetDurumu(
            AsamaHesapla(liste, StajAsamasi.Staj1, ayar.Staj1Gun),
            AsamaHesapla(liste, StajAsamasi.Staj2, ayar.Staj2Gun));
    }
}
