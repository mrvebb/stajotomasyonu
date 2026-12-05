using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Sisteme giriş yapan herkes (öğrenci, komisyon, iş yeri sorumlusu, KPTO).
// Ad/Soyad/Telefon burada tutulur; rol bazlı detaylar 1-1 ilişkili tablolardadır.
public class Kullanici
{
    public int KullaniciID { get; set; }
    public string Email { get; set; } = null!;
    public string SifreHash { get; set; } = null!;
    public Rol Rol { get; set; }
    public string Ad { get; set; } = null!;
    public string Soyad { get; set; } = null!;
    public string? Telefon { get; set; }
    public bool AktifMi { get; set; } = true;

    // Komisyon şifreyi sıfırladığında kullanıcı ilk girişte şifresini değiştirmelidir
    public bool SifreDegistirmeliMi { get; set; }

    // Öğrencinin kendi açtığı hesap, e-postasına gönderilen kod girilene kadar kullanılamaz.
    // Komisyonun açtığı hesaplar doğrulanmış sayılır.
    public bool EpostaDogrulandiMi { get; set; } = true;
    public string? DogrulamaKoduHash { get; set; }
    public DateTime? DogrulamaKoduSonGecerlilik { get; set; }
    public DateTime? DogrulamaKoduGonderimTarihi { get; set; }
    public int DogrulamaDenemeSayisi { get; set; }
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? SonGirisTarihi { get; set; }

    public Ogrenci? Ogrenci { get; set; }
    public KomisyonUyesi? KomisyonUyesi { get; set; }
    public IsyeriSorumlusu? IsyeriSorumlusu { get; set; }
    public ICollection<Bildirim> Bildirimler { get; set; } = new List<Bildirim>();

    // Birim hesaplarında (ör. KPTO) soyad boş olabilir
    public string AdSoyad => $"{Ad} {Soyad}".Trim();
}
