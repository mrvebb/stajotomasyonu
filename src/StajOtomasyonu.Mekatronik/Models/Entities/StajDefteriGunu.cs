using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Staj defterinin bir günü. Öğrenci o günün rapor sayfasını (Rapor Sayfası şablonuyla hazırlanmış
// dosya) yükler ve sisteme kısa bir günlük özet yazar. Sorumlunun e-imzalı onayı Form 3 yerine geçer.
public class StajDefteriGunu
{
    public int GunID { get; set; }
    public int BasvuruID { get; set; }
    public int GunNo { get; set; }
    public DateOnly Tarih { get; set; }
    public string CalismaKonusu { get; set; } = null!;

    // Günlük özet (ayrıntılı anlatım yüklenen rapor sayfasındadır)
    public string Icerik { get; set; } = null!;
    public DevamDurumu DevamDurumu { get; set; } = DevamDurumu.Geldi;

    // O güne ait rapor sayfası dosyası (PDF)
    public string? SayfaDosyaAdi { get; set; }
    public string? SayfaDosyaYolu { get; set; }
    public long? SayfaDosyaBoyutu { get; set; }

    public GunOnayDurumu SorumluOnayi { get; set; } = GunOnayDurumu.Bekliyor;
    public string? SorumluNotu { get; set; }
    public DateTime? OnayTarihi { get; set; }

    // Sorumlunun e-imzası (onaylandığında)
    public int? ImzaID { get; set; }
    public ElektronikImza? Imza { get; set; }

    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? GuncellemeTarihi { get; set; }

    public StajBasvurusu Basvuru { get; set; } = null!;
    public ICollection<DefterEki> Ekler { get; set; } = new List<DefterEki>();
}

// Güne ait ek görsel/belge (ekran görüntüsü, şema vb. - isteğe bağlı)
public class DefterEki
{
    public int EkID { get; set; }
    public int GunID { get; set; }
    public string DosyaAdi { get; set; } = null!;
    public string DosyaYolu { get; set; } = null!;
    public string? Aciklama { get; set; }
    public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;

    public StajDefteriGunu Gun { get; set; } = null!;
}
