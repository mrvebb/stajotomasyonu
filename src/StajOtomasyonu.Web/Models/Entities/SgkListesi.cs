namespace StajOtomasyonu.Web.Models.Entities;

// KPTO'nun sigorta (SGK) işe girişini yaptığı öğrencileri staj komisyonuna gönderdiği Excel listesi.
// Gönderim anındaki liste dosya olarak saklanır; listeye giren başvurular SgkListesiID ile işaretlenir ve
// bir sonraki gönderimde tekrar yer almaz.
public class SgkListesi
{
    public int SgkListesiID { get; set; }
    public DateTime GonderimTarihi { get; set; } = DateTime.Now;
    public int GonderenKullaniciID { get; set; }
    public int KayitSayisi { get; set; }
    public string DosyaAdi { get; set; } = null!;
    public string DosyaYolu { get; set; } = null!;

    public Kullanici GonderenKullanici { get; set; } = null!;
    public ICollection<StajBasvurusu> Basvurular { get; set; } = new List<StajBasvurusu>();
}
