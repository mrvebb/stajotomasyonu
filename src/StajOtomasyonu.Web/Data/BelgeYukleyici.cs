using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// Belgeler tablosu boşsa, proje içindeki "Belgeler" klasöründe duran bölüm belgelerini
// (yönerge, rehber, form şablonları) "Dosyalar" bölümüne ekler.
// Sonradan komisyon panelinden yeni belge eklenebilir veya bunlar değiştirilebilir.
public static class BelgeYukleyici
{
    private static readonly (string Dosya, string Baslik, BelgeKategorisi Kategori)[] VarsayilanBelgeler =
    [
        ("01-yonerge.pdf", "01 Yönerge.pdf", BelgeKategorisi.Yonerge),
        ("02-uygulama-esaslari.pdf", "02 Uygulama Esasları.pdf", BelgeKategorisi.Yonerge),
        ("03-akis-diyagrami.pdf", "03 Akış Diyagramı.pdf", BelgeKategorisi.Yonerge),
        ("04-rehber.pdf", "04 Rehber.pdf", BelgeKategorisi.Yonerge),
        ("05-sss.pdf", "05 Sıkça Sorulan Sorular.pdf", BelgeKategorisi.Yonerge),
        ("form1-staj-basvuru-formu.docx", "FORM1 Staj Başvuru Formu.docx", BelgeKategorisi.Form),
        ("form2-staj-kabul-formu.docx", "FORM2 Staj Kabul Formu.docx", BelgeKategorisi.Form),
        ("form3-staj-devam-formu.docx", "FORM3 Staj Devam Formu.docx", BelgeKategorisi.Form),
        ("form4-staj-degerlendirme-formu.docx", "FORM4 Staj Değerlendirme Formu.docx", BelgeKategorisi.Form),
        ("form7-staj-iptal-formu.docx", "FORM7 Staj İptal Formu.docx", BelgeKategorisi.Form),
        ("rapor-kapagi.docx", "Rapor Kapağı.docx", BelgeKategorisi.Sablon),
        ("rapor-sayfasi.docx", "Rapor Sayfası.docx", BelgeKategorisi.Sablon),
    ];

    public static async Task YukleAsync(StajDbContext db, DosyaServisi dosyalar, string kaynakKlasor)
    {
        if (await db.Belgeler.AnyAsync())
            return;

        var sira = 0;
        foreach (var (dosya, baslik, kategori) in VarsayilanBelgeler)
        {
            sira++;
            var yol = Path.Combine(kaynakKlasor, dosya);
            // Klasörde olmayan belge atlanır; komisyon sonradan panelden ekleyebilir
            if (!File.Exists(yol)) continue;

            var kayit = await dosyalar.KaydetAsync(await File.ReadAllBytesAsync(yol), "belgeler", baslik);
            db.Belgeler.Add(new Belge
            {
                Baslik = baslik, Kategori = kategori, DosyaAdi = baslik, DosyaYolu = kayit.DosyaYolu,
                IcerikTipi = kayit.IcerikTipi, DosyaBoyutu = kayit.Boyut, Sira = sira
            });
        }
        await db.SaveChangesAsync();
    }
}
