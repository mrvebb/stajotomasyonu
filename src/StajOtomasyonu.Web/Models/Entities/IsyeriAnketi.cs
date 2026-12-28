namespace StajOtomasyonu.Web.Models.Entities;

// Öğrencinin staj yaptığı iş yerini puanladığı kısa anket (4 soru, 1-5 puan).
// İş yeri sorumlusu bu anketi HİÇBİR sayfada göremez. Komisyon ve bölüm başkanı adıyla, diğer öğrenciler isimsiz görür.
public class IsyeriAnketi
{
    public int AnketID { get; set; }
    public int BasvuruID { get; set; }

    public byte Ilgi { get; set; }
    public byte Ogrenme { get; set; }
    public byte Ortam { get; set; }
    public byte Tavsiye { get; set; }

    public string? Gorus { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;

    public StajBasvurusu Basvuru { get; set; } = null!;

    public double Ortalama => (Ilgi + Ogrenme + Ortam + Tavsiye) / 4.0;
}
