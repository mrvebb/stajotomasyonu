using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// İş yeri sorumlusunun sistem üzerinden verdiği elektronik onay (e-imza) kaydı.
// Sorumlu her onayda e-postasına gönderilen doğrulama kodunu girer; sistem, onaylanan içeriğin özetini (SHA-256)
// ve sunucuya ait gizli anahtarla üretilen imza değerini (HMAC-SHA256) saklar.
// Böylece onayın başkası tarafından verilmediği ve belgenin sonradan değiştirilmediği doğrulanabilir.
public class ElektronikImza
{
    public int ImzaID { get; set; }

    // Rapor çıktısında ve doğrulama sayfasında gösterilen kod: XXXX-XXXX-XXXX-XXXX
    public string KisaKod { get; set; } = null!;
    public string ImzaDegeri { get; set; } = null!;   // HMAC-SHA256 (hex)
    public string IcerikOzeti { get; set; } = null!;  // imzalanan içeriğin SHA-256 özeti (hex)

    public ImzaBelgeTuru BelgeTuru { get; set; }
    public int KayitID { get; set; }                  // GunID veya DegerlendirmeID

    public int SorumluID { get; set; }
    public int KullaniciID { get; set; }
    public DateTime ImzaTarihi { get; set; }
    public string? IpAdresi { get; set; }
    public string? TarayiciBilgisi { get; set; }

    // Onayı yetkilendiren e-posta doğrulama kodu (demo verisindeki imzalarda boştur)
    public int? OnayKoduID { get; set; }

    public IsyeriSorumlusu Sorumlu { get; set; } = null!;
    public OnayKodu? OnayKodu { get; set; }
}
