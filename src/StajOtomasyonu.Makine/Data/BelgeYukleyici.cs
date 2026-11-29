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
    // Makine Mühendisliği bölüm web sayfasındaki staj belgeleri (STAJ BELGELERİ). Form 6 (Zorunlu Staj Belgesi) KPTO'dan alınır.
    private static readonly (string Dosya, string Baslik, BelgeKategorisi Kategori)[] VarsayilanBelgeler =
    [
        ("bolum-yonergesi.docx", "Bölüm Staj Yönergesi.docx", BelgeKategorisi.Yonerge),
        ("fakulte-yonergesi.pdf", "Teknoloji Fakültesi Staj Yönergesi.pdf", BelgeKategorisi.Yonerge),
        ("is-akis-diyagrami.pdf", "Staj İş Akış Diyagramı.pdf", BelgeKategorisi.Yonerge),
        ("form1.doc", "FORM1 Staj Başvuru Formu.doc", BelgeKategorisi.Form),
        ("form2.xls", "FORM2 Staj Kabul Formu.xls", BelgeKategorisi.Form),
        ("form3.doc", "FORM3 Staj Devam Formu.doc", BelgeKategorisi.Form),
        ("form4.doc", "FORM4 Staj Değerlendirme Formu.doc", BelgeKategorisi.Form),
        ("form5-beyan.docx", "FORM5 Staj Öğrenci Beyan ve Taahhütnamesi.docx", BelgeKategorisi.Form),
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
