namespace StajOtomasyonu.Web.Models.Entities;

public class Ogrenci
{
    public int OgrenciID { get; set; }
    public int KullaniciID { get; set; }
    public string OgrenciNo { get; set; } = null!;
    public string TCKN { get; set; } = null!;
    public byte Sinif { get; set; }

    // Fakülte Yönergesi 5-c: staja başlamak için en az 4 yarıyıl tamamlanmış olmalı
    public byte TamamlananYariyil { get; set; }

    // Öğrencinin kendi kaydında yarıyıl sorulmaz: bulunduğu sınıfın sonunda tamamlayacağı yarıyıl sayılır
    // (2. sınıf → 4, Staj 1'e; 3. sınıf → 6, Staj 2'ye başvurabilir). Komisyon gerekirse öğrenci kartından düzeltir.
    public static byte SiniftanYariyil(byte sinif) => (byte)(sinif * 2);

    // Mezun öğrencinin hesabı salt okunurdur: geçmiş staj bilgilerini görür, yeni işlem yapamaz (bkz. MezunFiltresi).
    // Mezuniyeti komisyon öğrenci kartından işaretler.
    public bool MezunMu { get; set; }
    public DateOnly? MezuniyetTarihi { get; set; }

    public Kullanici Kullanici { get; set; } = null!;
    public ICollection<StajBasvurusu> Basvurular { get; set; } = new List<StajBasvurusu>();
}
