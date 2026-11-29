using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Yıllara göre takip ve her yıl değişen son teslim tarihleri için
public class AkademikDonem
{
    public int DonemID { get; set; }
    public string AkademikYil { get; set; } = null!; // ör. "2025-2026"
    public DonemTipi DonemTipi { get; set; }
    public DateOnly BaslangicTarihi { get; set; }
    public DateOnly BitisTarihi { get; set; }
    public DateOnly BasvuruSonTarihi { get; set; }

    // Evrakı eksik bulunan başvuruların tamamlanıp yeniden gönderilebileceği son tarih
    public DateOnly EvrakSonTarihi { get; set; }
    public DateOnly RaporSonTarihi { get; set; }
    public bool AktifMi { get; set; }

    public ICollection<StajBasvurusu> Basvurular { get; set; } = new List<StajBasvurusu>();

    public string Ad => $"{AkademikYil} {DonemTipi}";
}

// Anahtar/değer ayarları (staj gün sayıları, süre sınırları vb.)
public class SistemAyari
{
    public string Anahtar { get; set; } = null!;
    public string Deger { get; set; } = null!;
    public string? Aciklama { get; set; }
}

// İş günü hesabında düşülecek resmi tatiller (Fakülte Yönergesi 5-d)
public class ResmiTatil
{
    public int TatilID { get; set; }
    public DateOnly Tarih { get; set; }
    public string Aciklama { get; set; } = null!;
}

public class EvrakTipi
{
    public int EvrakTipiID { get; set; }
    public string Kod { get; set; } = null!;
    public string Ad { get; set; } = null!;
    public string? Aciklama { get; set; }
    public bool ZorunluMu { get; set; }
    public Rol YukleyenRol { get; set; }
    public int Sira { get; set; }

    public ICollection<StajEvraki> Evraklar { get; set; } = new List<StajEvraki>();
}
