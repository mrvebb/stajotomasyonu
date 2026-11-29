using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Anasayfadaki "Dosyalar" bölümünde herkesin indirebileceği yönerge, form ve şablonlar
public class Belge
{
    public int BelgeID { get; set; }
    public string Baslik { get; set; } = null!;     // ör. "FORM2 Staj Kabul Formu.docx"
    public BelgeKategorisi Kategori { get; set; }
    public string DosyaAdi { get; set; } = null!;   // indirilirken kullanılacak ad
    public string DosyaYolu { get; set; } = null!;
    public string IcerikTipi { get; set; } = null!;
    public long DosyaBoyutu { get; set; }
    public int Sira { get; set; }
    public bool YayindaMi { get; set; } = true;
    public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;
}
