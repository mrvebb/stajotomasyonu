using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// İşlem geçmişi (denetim kaydı): sistemde veri değiştiren her işlem ile giriş / çıkış denemeleri arka planda kaydedilir.
// Kayıtlar silinmez ve değiştirilmez. Kişi ve staj bilgisi işlem anındaki haliyle metin olarak da saklanır;
// böylece kullanıcı veya staj sonradan silinse bile kayıt okunabilir kalır (bu yüzden yabancı anahtar yoktur).
public class IslemKaydi
{
    public long IslemKaydiID { get; set; }
    public DateTime Tarih { get; set; }

    // İşlemi yapan (giriş yapmamış ziyaretçide boş)
    public int? KullaniciID { get; set; }
    public string AdSoyad { get; set; } = null!;
    public string? Eposta { get; set; }
    public Rol? Rol { get; set; }
    public string? IpAdresi { get; set; }

    public string Islem { get; set; } = null!;        // ör. "Defter günü onaylandı"
    public string? Hedef { get; set; }                // ör. "Merve Biçer (233301047) · Staj 1 · 2025-2026"
    public int? BasvuruID { get; set; }               // staj dosyasındaki geçmiş için
    public bool Basarili { get; set; } = true;        // hatalı giriş denemelerinde false
    public string? Kaynak { get; set; }               // teknik adres: Alan/Kontrolcü/Eylem
}
