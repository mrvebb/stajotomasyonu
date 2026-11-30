using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

public class StajEvraki
{
    public int EvrakID { get; set; }
    public int BasvuruID { get; set; }
    public int EvrakTipiID { get; set; }

    public string DosyaAdi { get; set; } = null!;  // kullanıcının yüklediği orijinal ad
    public string DosyaYolu { get; set; } = null!; // sunucuda saklanan göreli yol
    public long DosyaBoyutu { get; set; }
    public string IcerikTipi { get; set; } = null!;

    public int YukleyenKullaniciID { get; set; }
    public DateTime YuklenmeTarihi { get; set; } = DateTime.Now;

    public EvrakDurumu Durum { get; set; } = EvrakDurumu.Bekliyor;
    public string? RedNedeni { get; set; }
    public int? InceleyenKullaniciID { get; set; }
    public DateTime? IncelemeTarihi { get; set; }

    // Islak imzalı asıl nüshanın staj komisyonuna teslim edilip edilmediği
    public bool AsilTeslimAlindiMi { get; set; }
    public DateTime? AsilTeslimTarihi { get; set; }

    public StajBasvurusu Basvuru { get; set; } = null!;
    public EvrakTipi EvrakTipi { get; set; } = null!;
    public Kullanici YukleyenKullanici { get; set; } = null!;
    public Kullanici? InceleyenKullanici { get; set; }
}
