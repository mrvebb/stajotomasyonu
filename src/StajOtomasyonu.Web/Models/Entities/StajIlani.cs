using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Firma havuzu: işyeri sorumlusunun firması adına yayınladığı staj ilanı.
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
    public StajAsamasi? StajAsamasi { get; set; } // null: Staj 1 ve Staj 2 için
    public int Kontenjan { get; set; } = 1;
    public DateOnly? BaslangicTarihi { get; set; }
    public DateOnly SonBasvuruTarihi { get; set; }
    public string? IletisimEposta { get; set; }

    public bool YayindaMi { get; set; } = true;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    public Firma Firma { get; set; } = null!;
    public IsyeriSorumlusu Sorumlu { get; set; } = null!;
}
