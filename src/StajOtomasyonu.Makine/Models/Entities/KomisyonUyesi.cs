using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Bölüm staj komisyonu üyesi (başkan veya üye)
public class KomisyonUyesi
{
    public int UyeID { get; set; }
    public int KullaniciID { get; set; }
    public string Unvan { get; set; } = null!;
    public KomisyonGorevi Gorev { get; set; }

    public Kullanici Kullanici { get; set; } = null!;
    public ICollection<KomisyonKarari> Kararlar { get; set; } = new List<KomisyonKarari>();
}
