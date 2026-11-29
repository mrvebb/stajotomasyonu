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
    // Elektrik-Elektronik Mühendisliği bölüm web sayfasındaki staj dokümanları (Staj Dökümanları, 2026)
    private static readonly (string Dosya, string Baslik, BelgeKategorisi Kategori)[] VarsayilanBelgeler =
    [
        ("yonerge.pdf", "Fakülte Staj Uygulama Yönergesi.pdf", BelgeKategorisi.Yonerge),
        ("staj-sureci-2026.pdf", "Staj Süreci (2026).pdf", BelgeKategorisi.Yonerge),
        ("firma-listesi.pdf", "Önerilen Staj Yerleri Firma Listesi.pdf", BelgeKategorisi.Yonerge),
        ("form1.pdf", "FORM1 Staj Başvuru Formu.pdf", BelgeKategorisi.Form),
        ("form2.pdf", "FORM2 Staj Kabul Formu.pdf", BelgeKategorisi.Form),
        ("form3.pdf", "FORM3 Staj Devam Formu.pdf", BelgeKategorisi.Form),
        ("form4.pdf", "FORM4 Staj Değerlendirme Formu.pdf", BelgeKategorisi.Form),
        ("form16.pdf", "FORM16 Stajyer Ücretlerine İşsizlik Fonu Katkısı Bilgi Formu.pdf", BelgeKategorisi.Form),
        ("iptal-dilekcesi.doc", "Dilekçe 1 Staj İptal Dilekçesi.doc", BelgeKategorisi.Form),
        ("rapor-kapagi.docx", "Rapor Kapağı.docx", BelgeKategorisi.Sablon),
        // Başlığı "Rapor Sayfası" ile başlamalı: öğrenci defter ekranındaki şablon bağlantısı bu belgeyi bulur
        ("rapor-ic-sayfa.docx", "Rapor Sayfası (Staj Rapor İç Sayfa).docx", BelgeKategorisi.Sablon),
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
