using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Form 4 - Staj Değerlendirme Formu. Yönerge Madde 12 gereği GİZLİ: öğrenci göremez.
public class IsyeriDegerlendirmesi
{
    public int DegerlendirmeID { get; set; }
    public int BasvuruID { get; set; }
    public int SorumluID { get; set; }

    // 1-5 arası puanlar (1 = Çok yetersiz … 5 = Çok iyi). Makine Mühendisliği Form-4 kriterleri:
    public byte MeslekiBilgi { get; set; }         // Alan bilgisi
    public byte IseIlgiVeIstek { get; set; }       // Motivasyonu
    public byte CalismaHizi { get; set; }          // Bilgilerini uygulama becerisi
    public byte IletisimVeUyum { get; set; }       // İnisiyatif kullanabilmesi
    public byte DevamDuzeni { get; set; }          // Yaptığı işlerin kalitesi
    public byte KurumKurallarinaUyum { get; set; } // Kurum ortamına uygun davranışı
    public byte Sorumluluk { get; set; }           // Sorumluluğu
    public byte KisilerArasiUyum { get; set; }     // Kişiler arası ilişkilerindeki uyumluluğu

    // Form-4 II: Kazandığı/geliştirdiği beceriler (Gorus) · III: Kendini geliştirebilmesi için öneriler
    public string? GelisimOnerisi { get; set; }

    public bool DevamYeterliMi { get; set; }
    public IsyeriSonucu GenelSonuc { get; set; }
    public string? Gorus { get; set; }
    public DateTime DegerlendirmeTarihi { get; set; } = DateTime.Now;

    // Sorumlunun e-imzası
    public int? ImzaID { get; set; }
    public ElektronikImza? Imza { get; set; }

    public StajBasvurusu Basvuru { get; set; } = null!;
    public IsyeriSorumlusu Sorumlu { get; set; } = null!;
}

// Komisyonun başvuru onayı, final değerlendirme ve itiraz kararları
public class KomisyonKarari
{
    public int KararID { get; set; }
    public int BasvuruID { get; set; }
    public int UyeID { get; set; }
    public KararAsamasi KararAsamasi { get; set; }
    public KararSonucu Sonuc { get; set; }
    public int? KabulEdilenGun { get; set; }
    public string? Gerekce { get; set; }
    public DateTime? MulakatTarihi { get; set; }

    // Yönerge 10-e: rapor düzeltmesi istenirse verilen süre
    public DateOnly? DuzeltmeSonTarihi { get; set; }
    public DateTime KararTarihi { get; set; } = DateTime.Now;

    public StajBasvurusu Basvuru { get; set; } = null!;
    public KomisyonUyesi Uye { get; set; } = null!;
}

// Yönerge 10-k: sonuca ilandan itibaren 1 hafta içinde itiraz
public class Itiraz
{
    public int ItirazID { get; set; }
    public int BasvuruID { get; set; }
    public string Metin { get; set; } = null!;
    public DateTime ItirazTarihi { get; set; } = DateTime.Now;
    public ItirazDurumu Durum { get; set; } = ItirazDurumu.Bekliyor;
    public string? SonucAciklama { get; set; }
    public int? SonuclandiranUyeID { get; set; }
    public DateTime? SonucTarihi { get; set; }

    public StajBasvurusu Basvuru { get; set; } = null!;
    public KomisyonUyesi? SonuclandiranUye { get; set; }
}
