namespace StajOtomasyonu.Web.Models.Entities;

// Staj komisyonunun yayınladığı genel duyurular
public class Duyuru
{
    public int DuyuruID { get; set; }
    public string Baslik { get; set; } = null!;
    public string Icerik { get; set; } = null!;
    public DateTime YayinTarihi { get; set; } = DateTime.Now;
    public bool YayindaMi { get; set; } = true;
    public int OlusturanKullaniciID { get; set; }

    public Kullanici OlusturanKullanici { get; set; } = null!;
}

// Kullanıcıya özel sistem bildirimleri
public class Bildirim
{
    public int BildirimID { get; set; }
    public int KullaniciID { get; set; }
    public string Baslik { get; set; } = null!;
    public string Mesaj { get; set; } = null!;
    public string? Link { get; set; }
    public bool OkunduMu { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;

    public Kullanici Kullanici { get; set; } = null!;
}
