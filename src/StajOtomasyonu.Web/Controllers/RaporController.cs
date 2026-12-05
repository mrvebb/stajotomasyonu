using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Controllers;

// Staj defterinin yazdırılabilir rapor çıktısı. Bölüm Esasları 6-c'deki biçimde
// (Arial 12, iki yana hizalı, girintisiz, tek satır aralıklı, her gün en az bir sayfa) hazırlanır;
// öğrenci bu çıktıyı yazdırıp her sayfayı iş yerine imzalatıp kaşeletir.
[Authorize]
public class RaporController(StajDbContext db, Services.RaporPdfServisi pdf) : Controller
{
    public async Task<IActionResult> Cikti(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null) return NotFound();
        if (!User.ErisebilirMi(b) || User.Rol() == Rol.Kpto) return Forbid();
        return View(b);
    }

    // Aynı raporun PDF dosyası olarak indirilmesi (yazdırma penceresi açılmadan)
    public async Task<IActionResult> Pdf(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null) return NotFound();
        if (!User.ErisebilirMi(b) || User.Rol() == Rol.Kpto) return Forbid();
        var ad = $"staj-raporu-{b.Ogrenci.OgrenciNo}-{(b.StajAsamasi == StajAsamasi.Staj1 ? "staj1" : "staj2")}.pdf";
        return File(pdf.Rapor(b, Site), "application/pdf", ad);
    }

    private string Site => $"{Request.Scheme}://{Request.Host}";

    // Öğrencilerin raporun nasıl doldurulacağını görmesi için kurgusal bir örnek (giriş gerekmez).
    // Veritabanına dokunmaz; örnek staj bellekte oluşturulur.
    [AllowAnonymous]
    public IActionResult Ornek()
    {
        ViewData["Ornek"] = true;
        return View("Cikti", OrnekStaj());
    }

    [AllowAnonymous]
    public IActionResult OrnekPdf() => File(pdf.Rapor(OrnekStaj(), Site, ornek: true), "application/pdf", "staj-raporu-ornek.pdf");

    private static StajBasvurusu OrnekStaj()
    {
        var baslangic = new DateOnly(2026, 7, 6);
        var tarihler = Services.IsGunuHesaplayici.IsGunleri(baslangic, baslangic.AddDays(10), false, new HashSet<DateOnly>()).Take(5).ToList();
        var sorumlu = new IsyeriSorumlusu
        {
            Kullanici = new Kullanici { Ad = "Ahmet", Soyad = "Örnek" }, Unvan = "Yazılım Takım Lideri",
            MezuniyetBolumu = MezuniyetBolumu.BilgisayarMuhendisligi
        };
        var b = new StajBasvurusu
        {
            Ogrenci = new Ogrenci { Kullanici = new Kullanici { Ad = "Ad", Soyad = "Soyad" }, OgrenciNo = "000000000", Sinif = 3 },
            Firma = new Firma
            {
                FirmaAdi = "Örnek Yazılım Teknolojileri A.Ş.", FaaliyetAlani = FaaliyetAlani.Yazilim, Sektor = "Kurumsal Yazılım",
                Adres = "Örnek Mah. Teknokent Cad. No:1", Sehir = "Konya", Ulke = "Türkiye", Telefon = "0332 000 00 00", Eposta = "info@ornek.example"
            },
            Sorumlu = sorumlu,
            Donem = new AkademikDonem { AkademikYil = "2025-2026", DonemTipi = DonemTipi.Yaz },
            StajAsamasi = StajAsamasi.Staj1, Departman = "Yazılım Geliştirme",
            BaslangicTarihi = baslangic, BitisTarihi = new DateOnly(2026, 7, 31), ToplamIsGunu = 20,
            DefterGunleri = tarihler.Select((t, i) => new StajDefteriGunu
            {
                GunNo = i + 1, Tarih = t, DevamDurumu = DevamDurumu.Geldi,
                CalismaKonusu = DemoVeriYukleyici.OrnekGunler[i].Konu,
                Icerik = DemoVeriYukleyici.OrnekGunler[i].Detay + "\n\n" + OrnekAciklama
            }).ToList()
        };
        return b;
    }

    private const string OrnekAciklama =
        "Her gün için \"Rapor Sayfası\" şablonu (Word) kullanılarak en az bir sayfa yazılmalıdır: Arial 12 punto, iki yana hizalı, " +
        "paragraf girintisiz, tek satır aralıklı. O gün yapılan işler; kullanılan araç, yöntem ve teknolojiler; karşılaşılan problemler " +
        "ve çözümleri; hesaplamalar, şemalar ve kod parçaları ile öğrenilenler kendi cümlelerinizle anlatılmalıdır. Kitap, ders notu " +
        "veya internetten kopyalanan içerik kabul edilmez. Hazırlanan sayfa PDF olarak sisteme yüklenir, sisteme ayrıca kısa bir " +
        "günlük özet yazılır; iş yeri sorumlusu ikisini inceleyip e-imza ile onaylar. Sayfalar ayrıca ıslak imza ve kaşe ile onaylatılır.";
}
