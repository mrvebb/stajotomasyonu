namespace StajOtomasyonu.Web.Models.Entities;

// İş yeri sorumlusunun onay (e-imza) işlemi için e-postasına gönderilen 6 haneli doğrulama kodu.
// Her gönderim ayrı bir satırdır; sorumlunun yazdığı kod son gönderilen kodla eşleştirilir.
// Kod, şifreler gibi özeti (hash) alınarak saklanır ve bir kez kullanılınca geçersiz olur.
public class OnayKodu
{
    public int OnayKoduID { get; set; }
    public int KullaniciID { get; set; }

    public string KodHash { get; set; } = null!;
    public DateTime GonderimTarihi { get; set; }
    public DateTime SonGecerlilik { get; set; }
    public int DenemeSayisi { get; set; }

    // Kod doğru girilip bir onayda kullanıldığında dolar; dolu kod tekrar kullanılamaz
    public DateTime? KullanimTarihi { get; set; }
    public string? IpAdresi { get; set; }

    public Kullanici Kullanici { get; set; } = null!;
}
