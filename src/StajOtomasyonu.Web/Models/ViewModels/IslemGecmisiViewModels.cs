using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

// İşlem geçmişi (denetim kaydı) filtreleri
public class IslemGecmisiFiltre
{
    public string? Kisi { get; set; }          // ad, soyad veya e-posta
    public Rol? Rol { get; set; }
    public string? Islem { get; set; }         // işlem adında geçen metin
    public string? Hedef { get; set; }         // öğrenci / kurum / staj
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }
    public string? Ip { get; set; }
    public bool SadeceBasarisiz { get; set; }  // hatalı giriş denemeleri
    public int Sayfa { get; set; } = 1;
}

public class IslemGecmisiViewModel
{
    public const int SayfaBoyutu = 50;

    public IslemGecmisiFiltre Filtre { get; set; } = new();
    public List<IslemKaydi> Kayitlar { get; set; } = [];
    public int Toplam { get; set; }
    public int SayfaSayisi => Math.Max(1, (int)Math.Ceiling(Toplam / (double)SayfaBoyutu));
    public List<string> IslemTurleri { get; set; } = [];

    // Kayıtlardaki staj dosyasının açılacağı alan: "Admin" (Komisyon) veya "Bolum"
    public string Alan { get; set; } = "Admin";
}
