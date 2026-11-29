using System.ComponentModel.DataAnnotations;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Form 4 - Staj Değerlendirme Formu
public class Form4ViewModel
{
    public int BasvuruID { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Motivasyonu")]
    public byte IseIlgiVeIstek { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Sorumluluğu")]
    public byte Sorumluluk { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Alan bilgisi")]
    public byte MeslekiBilgi { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Bilgilerini uygulama becerisi")]
    public byte CalismaHizi { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "İnisiyatif kullanabilmesi")]
    public byte IletisimVeUyum { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Yaptığı işlerin kalitesi")]
    public byte DevamDuzeni { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Kurum ortamına uygun davranışı")]
    public byte KurumKurallarinaUyum { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Kişiler arası ilişkilerindeki uyumluluğu")]
    public byte KisilerArasiUyum { get; set; }

    [StringLength(2000), Display(Name = "Öğrencinin kendini daha iyi geliştirebilmesi için neler yapılabilir?")]
    public string? GelisimOnerisi { get; set; }

    [Display(Name = "Öğrencinin devam durumu yeterli")]
    public bool DevamYeterliMi { get; set; } = true;

    [Display(Name = "Genel Sonuç")]
    public IsyeriSonucu GenelSonuc { get; set; }

    [StringLength(2000), Display(Name = "Öğrencinin kurumunuzda kazandığı / geliştirdiği beceriler (bilimsel, pratik ve sosyal)")]
    public string? Gorus { get; set; }

    // Gösterim
    public StajBasvurusu? Basvuru { get; set; }
    public bool Duzenlenebilir { get; set; }
}
