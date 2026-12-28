using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Models.ViewModels;

public class BasvuruFormViewModel : IValidatableObject
{
    public int? BasvuruID { get; set; }

    // Komisyona gönderilmiş başvurunun düzenlenmesi: dönem, aşama ve firma değiştirilemez; değişiklikler kaydedilip bildirilir
    public bool GonderimSonrasi { get; set; }
    public BasvuruDurumu? Durum { get; set; }

    // Firmanın kabul ettiği ilan başvurusundan hazırlanan başvuru (yalnızca yeni başvuruda kullanılır)
    public int? IlanBasvuruID { get; set; }

    // Alttan devam zorunlu dersi olmayan öğrenci dönem seçmez (bkz. Validate)
    [Display(Name = "Akademik Dönem")]
    public int? DonemID { get; set; }

    [Display(Name = "Staj Aşaması")]
    public StajAsamasi StajAsamasi { get; set; }

    [Display(Name = "Staj Türü")]
    public StajTuru StajTuru { get; set; } = StajTuru.Zorunlu;

    [Display(Name = "Transkriptime göre alttan devam zorunluluğu olan dersim yok; staj dönemi açılmasını beklemeden, istediğim tarihte staja başlamak istiyorum.")]
    public bool DevamZorunluDersYok { get; set; }

    // Öğrenci 4. sınıfsa beyan kutusu gösterilir; işaretlenirse dönem seçilmez, tarihler dönemle sınırlanmaz
    public bool SerbestStajHakki { get; set; }
    public string SerbestEnErken { get; set; } = "";

    // ---- Firma: listeden seçilir ya da yeni firma bilgisi girilir ----
    public bool YeniFirmaMi { get; set; }

    [Display(Name = "Kurum")]
    public int? FirmaID { get; set; }

    [Display(Name = "Kurum Adı"), StringLength(200)]
    public string? FirmaAdi { get; set; }

    [Display(Name = "Faaliyet Alanı")]
    public FaaliyetAlani? FaaliyetAlani { get; set; }

    [StringLength(100), Display(Name = "Faaliyet alanı (elle)")]
    public string? FaaliyetAlaniDiger { get; set; }

    [Display(Name = "Sektör"), StringLength(100)]
    public string? Sektor { get; set; }

    [Display(Name = "Adres"), StringLength(500)]
    public string? Adres { get; set; }

    [Display(Name = "Şehir"), StringLength(50)]
    public string? Sehir { get; set; }

    [Display(Name = "Ülke"), StringLength(50)]
    public string? Ulke { get; set; } = "Türkiye";

    [Display(Name = "Kurum yurt dışında")]
    public bool YurtDisiMi { get; set; }

    [Display(Name = "Kurum Türü")]
    public KurumTuru? KurumTuru { get; set; }

    [Display(Name = "Kurum Telefonu"), StringLength(20)]
    public string? FirmaTelefon { get; set; }

    [Display(Name = "Kurum E-postası"), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(150)]
    public string? FirmaEposta { get; set; }

    // ---- İş yeri sorumlusu: listeden seçilir ya da yeni sorumlu bilgisi girilir ----
    public bool YeniSorumluMu { get; set; }

    [Display(Name = "İş Yeri Sorumlusu")]
    public int? SorumluID { get; set; }

    [Display(Name = "Sorumlu Adı"), StringLength(50)]
    public string? SorumluAd { get; set; }

    [Display(Name = "Sorumlu Soyadı"), StringLength(50)]
    public string? SorumluSoyad { get; set; }

    [Display(Name = "Sorumlu E-postası"), EmailAddress(ErrorMessage = "Geçerli bir e-posta giriniz."), StringLength(150)]
    public string? SorumluEmail { get; set; }

    [Display(Name = "Sorumlu Telefonu"), StringLength(20)]
    public string? SorumluTelefon { get; set; }

    [Display(Name = "Sorumlu Unvanı"), StringLength(100)]
    public string? SorumluUnvan { get; set; }

    [Display(Name = "Sorumlunun Mezun Olduğu Bölüm")]
    public MezuniyetBolumu? SorumluMezuniyet { get; set; }

    [Display(Name = "Sorumlunun Mezun Olduğu Üniversite"), StringLength(150)]
    public string? SorumluUniversite { get; set; }

    [Display(Name = "Mezuniyet Yılı"), Range(1950, 2100, ErrorMessage = "Geçerli bir mezuniyet yılı giriniz.")]
    public short? SorumluMezuniyetYili { get; set; }

    [Display(Name = "Sorumlunun belirtilen bölümden mezun olduğunu beyan ederim.")]
    public bool SorumluMezuniyetOnay { get; set; }

    // ---- Başvuru evrakları: Form 2 ve SPAS başvuruyla birlikte yüklenir ----
    [Display(Name = "Form 2 - Staj Kabul Formu")]
    public IFormFile? Form2Dosya { get; set; }

    [Display(Name = "SPAS Müstehaklık Belgesi")]
    public IFormFile? SpasDosya { get; set; }

    // Yalnızca alttan devam zorunlu dersi olmadığını beyan eden öğrenciden formda istenir
    [Display(Name = "Transkript")]
    public IFormFile? TranskriptDosya { get; set; }

    [Required(ErrorMessage = "Öğrenci Beyan ve Taahhütnamesi'nde sigorta durumunuzu seçiniz.")]
    [Display(Name = "Sigorta beyanı")]
    public SigortaBeyani? SigortaBeyani { get; set; }

    // Düzenlemede daha önce yüklenmiş evrakın adı (yeniden yüklemek isteğe bağlıdır)
    public string? MevcutForm2 { get; set; }
    public string? MevcutSpas { get; set; }
    public string? MevcutTranskript { get; set; }

    // ---- Staj bilgileri ----
    [Required(ErrorMessage = "Departman / birim zorunludur.")]
    [Display(Name = "Departman / Birim"), StringLength(100)]
    public string Departman { get; set; } = "";

    [Required(ErrorMessage = "Başlangıç tarihi zorunludur.")]
    [Display(Name = "Başlangıç Tarihi")]
    public DateOnly? BaslangicTarihi { get; set; }

    [Required(ErrorMessage = "Bitiş tarihi zorunludur.")]
    [Display(Name = "Bitiş Tarihi")]
    public DateOnly? BitisTarihi { get; set; }

    [Display(Name = "Kurumda Cumartesi günleri de çalışılıyor (belgelenmek kaydıyla)")]
    public bool CumartesiDahilMi { get; set; }

    // ---- Form seçim listeleri ----
    public List<SelectListItem> Donemler { get; set; } = [];
    public List<SelectListItem> Firmalar { get; set; } = [];
    // Daha önce öğrencilerin staj yaptığı yerler (en çok stajyer alan önce)
    public List<GecmisStajYeri> GecmisStajYerleri { get; set; } = [];
    // Öğrencinin aktif başvurusu olan aşamalar (yeniden seçilemez)
    public List<StajAsamasi> DoluAsamalar { get; set; } = [];
    // FirmaID → öğrenci anketi ortalaması ve sayısı
    public string PuanlarJson { get; set; } = "{}";
    public string SorumlularJson { get; set; } = "[]";
    public string DonemlerJson { get; set; } = "[]";
    public int Staj1Gun { get; set; }
    public int Staj2Gun { get; set; }
    public int StajMaxGun { get; set; } = 30;
    public int MinBasvuruOnceHafta { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (DonemID is null && !DevamZorunluDersYok) yield return new("Akademik dönem seçiniz.", [nameof(DonemID)]);

        if (YeniFirmaMi)
        {
            if (string.IsNullOrWhiteSpace(FirmaAdi)) yield return new("Kurum adı zorunludur.", [nameof(FirmaAdi)]);
            if (FaaliyetAlani is null) yield return new("Kurumun faaliyet alanını seçiniz.", [nameof(FaaliyetAlani)]);
            else if (FaaliyetAlani == Enums.FaaliyetAlani.Diger && string.IsNullOrWhiteSpace(FaaliyetAlaniDiger))
                yield return new("\"Diğer\" seçtiyseniz faaliyet alanını yazınız.", [nameof(FaaliyetAlaniDiger)]);
            if (KurumTuru is null) yield return new("Kurum türünü seçiniz.", [nameof(KurumTuru)]);
            if (string.IsNullOrWhiteSpace(Adres)) yield return new("Kurum adresi zorunludur.", [nameof(Adres)]);
            if (string.IsNullOrWhiteSpace(Sehir)) yield return new("Şehir zorunludur.", [nameof(Sehir)]);
            else if (!YurtDisiMi && Infrastructure.Iller.Bul(Sehir) is null) yield return new("Listeden bir il seçiniz.", [nameof(Sehir)]);
        }
        else if (FirmaID is null)
            yield return new("Kurum seçiniz veya yeni kurum bilgisi giriniz.", [nameof(FirmaID)]);

        if (YeniSorumluMu)
        {
            if (string.IsNullOrWhiteSpace(SorumluAd)) yield return new("Sorumlunun adı zorunludur.", [nameof(SorumluAd)]);
            if (string.IsNullOrWhiteSpace(SorumluSoyad)) yield return new("Sorumlunun soyadı zorunludur.", [nameof(SorumluSoyad)]);
            if (string.IsNullOrWhiteSpace(SorumluEmail)) yield return new("Sorumlunun e-postası zorunludur (sisteme giriş için).", [nameof(SorumluEmail)]);
            if (SorumluMezuniyet is null) yield return new("Sorumlunun mezun olduğu bölümü seçiniz.", [nameof(SorumluMezuniyet)]);
            if (string.IsNullOrWhiteSpace(SorumluUniversite)) yield return new("Sorumlunun mezun olduğu üniversiteyi yazınız.", [nameof(SorumluUniversite)]);
            if (!SorumluMezuniyetOnay) yield return new("Sorumlunun mezuniyet bölümünü onaylamanız gerekir.", [nameof(SorumluMezuniyetOnay)]);
        }
        else if (SorumluID is null)
            yield return new("İş yeri sorumlusunu seçiniz veya yeni sorumlu bilgisi giriniz.", [nameof(SorumluID)]);
    }
}

public record GecmisStajYeri(int FirmaID, string FirmaAdi, string Sehir, FaaliyetAlani FaaliyetAlani, int StajyerSayisi, List<string> Departmanlar);

public class BasvuruDetayViewModel
{
    public StajBasvurusu Basvuru { get; set; } = null!;
    public StajAyarlari Ayar { get; set; } = null!;
    public List<EvrakTipi> YuklenebilirTipler { get; set; } = [];
    public List<string> GonderimEksikleri { get; set; } = [];
    public List<string> RaporEksikleri { get; set; } = [];
    public DateTime? DefterGonderimTarihi { get; set; }   // işlem geçmişinden
    public bool StajBaslatilabilir { get; set; }
    public string? BaslatmaEngeli { get; set; }
    public int DoldurulanGun { get; set; }
    public int OnaylananGun { get; set; }
    public bool IptalEdilebilir { get; set; }
    public bool Form7Gerekli { get; set; }
    // Komisyona gönderildikten sonra (staj başlamadan) düzenlenebilir mi?
    public bool GonderimSonrasiDuzenlenebilir { get; set; }
    // Devam eden stajda hastalık/mazeret izni eklenebilir mi?
    public bool IzinEklenebilir { get; set; }
    // Staj bittiyse öğrenci iş yerini puanlayabilir
    public bool AnketDoldurulabilir { get; set; }
}

// İş yeri anketi: 4 soru, 1-5 puan (sorular: AnketServisi.Sorular)
public class AnketFormViewModel
{
    private const string PuanHatasi = "Ankette her soruya 1-5 arası puan veriniz.";

    [Range(1, 5, ErrorMessage = PuanHatasi)] public byte Ilgi { get; set; }
    [Range(1, 5, ErrorMessage = PuanHatasi)] public byte Ogrenme { get; set; }
    [Range(1, 5, ErrorMessage = PuanHatasi)] public byte Ortam { get; set; }
    [Range(1, 5, ErrorMessage = PuanHatasi)] public byte Tavsiye { get; set; }

    [StringLength(500, ErrorMessage = "Görüşünüz en fazla 500 karakter olabilir.")]
    public string? Gorus { get; set; }
}

public class DefterGunuSatiri
{
    public int GunNo { get; set; }
    public DateOnly Tarih { get; set; }
    public StajDefteriGunu? Kayit { get; set; }
    public bool Gelecek { get; set; }
}

public class DefterViewModel
{
    public StajBasvurusu Basvuru { get; set; } = null!;
    public List<StajBasvurusu> DigerStajlar { get; set; } = [];
    public List<DefterGunuSatiri> Gunler { get; set; } = [];
    // Staj aralığındaki resmi tatiller: izinli sayılır, defter doldurulmaz (bilgi için listede gösterilir)
    public List<ResmiTatil> Tatiller { get; set; } = [];
    public bool Duzenlenebilir { get; set; }
    public int? SablonBelgeID { get; set; }
}

public class DefterGunuFormViewModel
{
    public int BasvuruID { get; set; }
    public DateOnly Tarih { get; set; }
    public int GunNo { get; set; }

    [Required(ErrorMessage = "Çalışma konusu zorunludur.")]
    [Display(Name = "Çalışma Konusu"), StringLength(200)]
    public string CalismaKonusu { get; set; } = "";

    [Required(ErrorMessage = "Günlük özet zorunludur.")]
    [Display(Name = "Günlük Özet"), StringLength(2000, ErrorMessage = "Günlük özet en fazla 2000 karakter olabilir.")]
    public string Icerik { get; set; } = "";

    // Sayfada gösterim için
    public StajDefteriGunu? Kayit { get; set; }
    public int MinKarakter { get; set; }
    public string FirmaAdi { get; set; } = "";
    public bool Duzenlenebilir { get; set; }
    public int? SablonBelgeID { get; set; }
}
