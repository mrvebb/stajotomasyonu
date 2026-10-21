using System.ComponentModel.DataAnnotations;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Form 4 - Staj Değerlendirme Formu
public class Form4ViewModel
{
    public int BasvuruID { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "İşe ilgi ve istek")]
    public byte IseIlgiVeIstek { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Sorumluluk")]
    public byte Sorumluluk { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Mesleki bilgi ve beceri")]
    public byte MeslekiBilgi { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Çalışma hızı ve verimlilik")]
    public byte CalismaHizi { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "İletişim ve uyum")]
    public byte IletisimVeUyum { get; set; }

    [Range(1, 5, ErrorMessage = "1-5 arası puan veriniz."), Display(Name = "Devam ve dakiklik")]
    public byte DevamDuzeni { get; set; }

    [Display(Name = "Öğrencinin devam durumu yeterli")]
    public bool DevamYeterliMi { get; set; } = true;

    [Display(Name = "Genel Sonuç")]
    public IsyeriSonucu GenelSonuc { get; set; }

    [Display(Name = "Görüş ve öneriler"), StringLength(2000)]
    public string? Gorus { get; set; }

    // Gösterim
    public StajBasvurusu? Basvuru { get; set; }
    public bool Duzenlenebilir { get; set; }
}
