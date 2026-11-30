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
    // Mekatronik Mühendisliği bölüm web sayfasındaki staj dokümanları (Formlar ve Belgeler). Bölüm sayfasındaki Fakülte
    // Staj Uygulama Yönergesi eski sürümdür (60 iş günü); yerine fakültenin güncel 2023 yönergesi (20+20 iş günü) konuldu.
    private static readonly (string Dosya, string Baslik, BelgeKategorisi Kategori)[] VarsayilanBelgeler =
    [
        ("fakulte-yonergesi.pdf", "Fakülte Staj Uygulama Yönergesi.pdf", BelgeKategorisi.Yonerge),
        ("staj-sureci.pdf", "Staj Süreci.pdf", BelgeKategorisi.Yonerge),
        ("form1.docx", "FORM1 Staj Başvuru Formu.docx", BelgeKategorisi.Form),
        ("form2.docx", "FORM2 Staj Kabul Formu.docx", BelgeKategorisi.Form),
        ("form3.docx", "FORM3 Staj Devam Formu.docx", BelgeKategorisi.Form),
        ("form4.docx", "FORM4 Staj Değerlendirme Formu.docx", BelgeKategorisi.Form),
        ("iptal-dilekcesi.doc", "Staj İptal Dilekçesi.doc", BelgeKategorisi.Form),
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
