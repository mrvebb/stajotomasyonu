using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Firma havuzu: iş yeri sorumlusunun firması adına yayınladığı staj ilanı.
// Öğrenciler yalnızca komisyonun uygun bulduğu firmaların yayındaki ilanlarını görür.
public class StajIlani
{
    public int IlanID { get; set; }
    public int FirmaID { get; set; }
    public int SorumluID { get; set; }

    public string Baslik { get; set; } = null!;
    public string Aciklama { get; set; } = null!;
    public string Departman { get; set; } = null!;
    public FaaliyetAlani FaaliyetAlani { get; set; }
    public StajTuru? StajTuru { get; set; } // null: zorunlu veya gönüllü staj için
    public int Kontenjan { get; set; } = 1;
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly SonBasvuruTarihi { get; set; }
    public string? IletisimEposta { get; set; }

    public bool YayindaMi { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public Firma Firma { get; set; } = null!;
    public IsyeriSorumlusu Sorumlu { get; set; } = null!;
    public ICollection<IlanBasvurusu> Basvurular { get; set; } = new List<IlanBasvurusu>();
}

// Öğrencinin firma havuzundaki bir ilana başvurusu. İlan sahibi firma kabul ederse öğrenci,
// o firma ve sorumluyla staj başvurusunu hazırlar; komisyon süreci bundan sonra başlar.
public class IlanBasvurusu
{
    public int IlanBasvuruID { get; set; }
    public int IlanID { get; set; }
    public int OgrenciID { get; set; }

    public string? Not { get; set; }
    public string? CvDosyaAdi { get; set; }
    public string? CvDosyaYolu { get; set; }

    public IlanBasvuruDurumu Durum { get; set; } = IlanBasvuruDurumu.Bekliyor;
    public DateTime BasvuruTarihi { get; set; } = DateTime.Now;

    // Kabul / ret bilgisi (firmanın sorumlularından herhangi biri cevaplayabilir)
    public DateTime? CevapTarihi { get; set; }
    public int? CevaplayanSorumluID { get; set; }
    public string? CevapNotu { get; set; }

    public StajIlani Ilan { get; set; } = null!;
    public Ogrenci Ogrenci { get; set; } = null!;
    public IsyeriSorumlusu? CevaplayanSorumlu { get; set; }

    // Kabulden sonra öğrencinin okula (komisyona) yaptığı staj başvurusu; iptal edilip yenisi yapılabilir
    public ICollection<StajBasvurusu> StajBasvurulari { get; set; } = new List<StajBasvurusu>();
}
