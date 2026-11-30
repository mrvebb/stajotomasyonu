using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Başarı oranı: sonuçlanan stajlar içinde "Başarılı" olanların yüzdesi
public record BasariSatiri(string Ad, int Toplam, int Sonuclanan, int Basarili, int Basarisiz)
{
    public double? BasariOrani => Sonuclanan == 0 ? null : 100.0 * Basarili / Sonuclanan;
}

public record SayimSatiri(string Ad, int Sayi, string? Aciklama = null);

public class IstatistikViewModel
{
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];

    public BasariSatiri Genel { get; set; } = new("Genel", 0, 0, 0, 0);
    public int StajyerSayisi { get; set; }
    public int FirmaSayisi { get; set; }
    public int SehirSayisi { get; set; }

    public List<BasariSatiri> Donemler { get; set; } = [];
    public List<SayimSatiri> Firmalar { get; set; } = [];
    public List<SayimSatiri> Sehirler { get; set; } = [];
    public List<SayimSatiri> FaaliyetAlanlari { get; set; } = [];
}

public record MezuniyetSatiri(int OgrenciID, string AdSoyad, string OgrenciNo, byte Sinif, byte TamamlananYariyil, MezuniyetDurumu Durum);

public class MezuniyetViewModel
{
    public string? Arama { get; set; }
    public string? Filtre { get; set; } // "uygun" | "eksik"
    public byte? Sinif { get; set; }
    public int Staj1Gun { get; set; }
    public int Staj2Gun { get; set; }
    public List<MezuniyetSatiri> Satirlar { get; set; } = [];
    public int ToplamOgrenci { get; set; }
    public int UygunSayisi { get; set; }
}
