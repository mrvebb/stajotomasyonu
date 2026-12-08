using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// Staj defterinin (raporun) PDF dosyası. Ön izleme sayfasıyla (Views/Rapor/Cikti) aynı düzendedir:
// kapak, iş yeri bilgileri ve her gün için bölümün "Rapor Sayfası" şablonu (üst bilgi tablosu + alt onay kutusu).
// Bölüm Esasları 6-c: Arial 12 punto, iki yana hizalı, paragraf girintisiz, tek satır aralıklı.
public class RaporPdfServisi(IWebHostEnvironment env, DosyaServisi dosyalar)
{
    // Windows'ta Arial / Times New Roman kullanılır. Docker (Linux) imajında bunlar yoktur; orada aynı
    // ölçülerdeki Liberation Sans / Liberation Serif (Dockerfile kurar), o da yoksa QuestPDF'in Lato'su kullanılır.
    // QuestPDF 2026.9'dan beri yüklü olmayan bir yazı tipi adı PDF üretimini durdurduğu için ad önceden seçilir.
    private const string Yedek = "Lato";
    private static readonly string Yazi = IlkMevcutYaziTipi("Arial", "Liberation Sans");
    private static readonly string Baslik = IlkMevcutYaziTipi("Times New Roman", "Liberation Serif");

    private static string IlkMevcutYaziTipi(params string[] adlar)
    {
        var mevcut = QuestPDF.Drawing.FontManager.GetSystemFonts()
            .Concat(QuestPDF.Drawing.FontManager.GetRegisteredFonts())
            .Select(f => f.FamilyName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return adlar.FirstOrDefault(mevcut.Contains) ?? Yedek;
    }

    private byte[]? logo;
    private byte[] Logo => logo ??= File.ReadAllBytes(Path.Combine(env.WebRootPath, "img", "selcuk-amblem.png"));

    // Tüm rapor: kapak + iş yeri bilgileri + günlük sayfalar
    public byte[] Rapor(StajBasvurusu b, string site, bool ornek = false)
    {
        var gunler = b.DefterGunleri.OrderBy(g => g.Tarih).ToList();
        return Document.Create(d =>
        {
            d.Page(p => { SayfaAyari(p, ornek); p.Content().Element(c => Kapak(c, b)); });
            d.Page(p =>
            {
                SayfaAyari(p, ornek);
                p.Header().Element(c => UstBilgi(c, b.BaslangicTarihi, "–"));
                p.Content().PaddingVertical(14).Element(c => IsYeriBilgileri(c, b));
            });
            foreach (var g in gunler)
                d.Page(p =>
                {
                    SayfaAyari(p, ornek);
                    p.Header().Element(c => UstBilgi(c, g.Tarih, g.GunNo.ToString()));
                    p.Content().PaddingVertical(14).Element(c => GunIcerigi(c, g));
                    p.Footer().Element(c => OnayKutusu(c, g.Imza, b.Sorumlu, site));
                });
            if (gunler.Count == 0)
                d.Page(p => { SayfaAyari(p, ornek); p.Content().Text("Staj defterine henüz giriş yapılmamıştır."); });
        }).WithMetadata(new DocumentMetadata
        {
            Title = $"Staj Raporu - {b.Ogrenci.Kullanici.AdSoyad} - {b.StajAsamasi.GorunenAd()}",
            Author = b.Ogrenci.Kullanici.AdSoyad, Creator = "Selçuk Üniversitesi Staj Otomasyonu"
        }).GeneratePdf();
    }

    // Tek günün rapor sayfası (öğrencinin sisteme yüklediği sayfa; imza alanı boş, ıslak imza/kaşe için)
    public byte[] GunSayfasi(StajDefteriGunu g) =>
        Document.Create(d => d.Page(p =>
        {
            SayfaAyari(p, false);
            p.Header().Element(c => UstBilgi(c, g.Tarih, g.GunNo.ToString()));
            p.Content().PaddingVertical(14).Element(c => GunIcerigi(c, g, notlar: false));
            p.Footer().Element(c => OnayKutusu(c, null, null, null));
        })).GeneratePdf();

    private static void SayfaAyari(PageDescriptor p, bool ornek)
    {
        p.Size(PageSizes.A4);
        p.MarginVertical(1.5f, Unit.Centimetre);
        p.MarginHorizontal(1.8f, Unit.Centimetre);
        p.DefaultTextStyle(x => x.FontFamily(Yazi, Yedek).FontSize(12).LineHeight(1.15f).FontColor(Colors.Black));
        if (ornek)
            p.Foreground().AlignCenter().AlignMiddle().Rotate(-30)
                .Text("ÖRNEK").FontSize(110).Bold().FontColor(Color.FromARGB(18, 15, 30, 69)).LetterSpacing(0.08f);
    }

    private void Kapak(IContainer c, StajBasvurusu b) => c.Column(col =>
    {
        col.Item().AlignCenter().Width(110).Image(Logo);
        col.Item().PaddingTop(8).AlignCenter().Text("T.C.\nSELÇUK ÜNİVERSİTESİ\nTEKNOLOJİ FAKÜLTESİ\nBİLGİSAYAR MÜHENDİSLİĞİ BÖLÜMÜ")
            .Bold().FontSize(13).LineHeight(1.5f).AlignCenter();
        col.Item().PaddingTop(1.5f, Unit.Centimetre).AlignCenter().Text("STAJ RAPORU").Bold().FontSize(26).LetterSpacing(0.08f);
        col.Item().PaddingTop(10).AlignCenter().Text(b.StajAsamasi == StajAsamasi.Staj1 ? "STAJ - I" : "STAJ - II").Bold().FontSize(16);
        col.Item().PaddingTop(2, Unit.Centimetre).Element(e => BilgiTablosu(e,
        [
            ("Öğrencinin Adı Soyadı", b.Ogrenci.Kullanici.AdSoyad),
            ("Öğrenci Numarası", b.Ogrenci.OgrenciNo),
            ("Sınıfı", b.Ogrenci.Sinif.ToString()),
            ("Staj Yapılan Kurum", b.Firma.FirmaAdi),
            ("Departman / Birim", b.Departman ?? ""),
            ("Staj Tarihleri", $"{b.BaslangicTarihi:dd.MM.yyyy} – {b.BitisTarihi:dd.MM.yyyy}"),
            ("Staj Süresi", $"{b.ToplamIsGunu} iş günü"),
            ("Akademik Dönem", $"{b.Donem.AkademikYil} {b.Donem.DonemTipi.GorunenAd()}"),
        ]));
        col.Item().PaddingTop(2, Unit.Centimetre).AlignCenter().Text($"KONYA – {b.BitisTarihi.Year}").FontSize(11);
    });

    private static void IsYeriBilgileri(IContainer c, StajBasvurusu b) => c.Column(col =>
    {
        var s = b.Sorumlu;
        col.Item().PaddingBottom(8).Text("İŞ YERİ BİLGİLERİ").Bold();
        col.Item().Element(e => BilgiTablosu(e,
        [
            ("İş Yeri Adı", b.Firma.FirmaAdi),
            ("İş Yeri Yetkilisi", s is null ? "" : s.Kullanici.AdSoyad + (string.IsNullOrEmpty(s.Unvan) ? "" : $" – {s.Unvan}")),
            ("Yetkilinin Mezuniyeti", s is null ? "" : $"{s.MezuniyetBolumu.GorunenAd()} – {s.UniversiteOzeti}"),
            ("Adresi", $"{b.Firma.Adres}, {b.Firma.Sehir} / {b.Firma.Ulke}"),
            ("Telefonu", b.Firma.Telefon ?? ""),
            ("E-posta", b.Firma.Eposta ?? ""),
            ("Faaliyet Alanı", b.Firma.FaaliyetAlaniAdi() + (string.IsNullOrEmpty(b.Firma.Sektor) ? "" : $" – {b.Firma.Sektor}")),
            ("Stajın Yapıldığı Birim", b.Departman ?? ""),
        ]));
        col.Item().PaddingTop(12).BorderLeft(3).BorderColor(Colors.Grey.Medium).PaddingLeft(8)
            .Text("İdari yapı, personel sayısı ve personel tanıtımı bölümün \"Rapor Kapağı\" şablonundaki tabloda ayrıntılı olarak verilir.")
            .FontSize(9.5f).FontColor(Colors.Grey.Darken2);
    });

    private static void BilgiTablosu(IContainer c, (string Etiket, string Deger)[] satirlar) => c.Table(t =>
    {
        t.ColumnsDefinition(k => { k.RelativeColumn(32); k.RelativeColumn(68); });
        foreach (var (etiket, deger) in satirlar)
        {
            t.Cell().Border(1).Background("#f1f1f1").Padding(5).Text(etiket).Bold().FontSize(11);
            t.Cell().Border(1).Padding(5).Text(deger).FontSize(11);
        }
    });

    // Rapor Sayfası şablonunun üst bilgi tablosu
    private void UstBilgi(IContainer c, DateOnly tarih, string sayfaNo) => c.Table(t =>
    {
        t.ColumnsDefinition(k => { k.RelativeColumn(28); k.RelativeColumn(48); k.RelativeColumn(11); k.RelativeColumn(13); });
        t.Cell().RowSpan(2).Border(1).Padding(4).AlignCenter().AlignMiddle().Column(col =>
        {
            col.Item().AlignCenter().Width(46).Image(Logo);
            col.Item().PaddingTop(2).AlignCenter().Text("SELÇUK ÜNİVERSİTESİ\nTEKNOLOJİ FAKÜLTESİ")
                .FontFamily(Baslik, Yedek).FontSize(7.5f).AlignCenter();
        });
        t.Cell().RowSpan(2).Border(1).Padding(4).AlignCenter().AlignMiddle()
            .Text("T.C.\nSELÇUK ÜNİVERSİTESİ\nTEKNOLOJİ FAKÜLTESİ\nBİLGİSAYAR MÜHENDİSLİĞİ BÖLÜMÜ\nSTAJ RAPORU")
            .FontFamily(Baslik, Yedek).Bold().FontSize(10.5f).LineHeight(1.3f).AlignCenter();
        t.Cell().Border(1).Padding(5).AlignMiddle().Text("Tarih").FontFamily(Baslik, Yedek).FontSize(10);
        t.Cell().Border(1).Padding(5).AlignMiddle().AlignCenter().Text(tarih.ToString("dd.MM.yyyy")).FontFamily(Baslik, Yedek).FontSize(10);
        t.Cell().Border(1).Padding(5).AlignMiddle().Text("Sayfa No:").FontFamily(Baslik, Yedek).FontSize(10);
        t.Cell().Border(1).Padding(5).AlignMiddle().AlignCenter().Text(sayfaNo).FontFamily(Baslik, Yedek).FontSize(10);
    });

    private void GunIcerigi(IContainer c, StajDefteriGunu g, bool notlar = true) => c.Column(col =>
    {
        col.Item().PaddingBottom(8).Text($"{g.GunNo}. GÜN – Çalışma Konusu: {g.CalismaKonusu}"
            + (g.DevamDurumu != DevamDurumu.Geldi ? $" ({g.DevamDurumu.GorunenAd()})" : "")).Bold();

        foreach (var paragraf in Paragraflar(g.Icerik))
            col.Item().PaddingBottom(10).Text(paragraf).Justify();

        if (!notlar) return;
        if (g.SayfaDosyaYolu is not null)
            col.Item().PaddingBottom(6).BorderLeft(3).BorderColor(Colors.Grey.Medium).PaddingLeft(8)
                .Text($"Bu günün ayrıntılı rapor sayfası öğrenci tarafından sisteme yüklenmiştir ({g.SayfaDosyaAdi}) ve iş yeri sorumlusunun e-imzasıyla birlikte doğrulanabilir.")
                .FontSize(9.5f).FontColor(Colors.Grey.Darken2).Justify();

        foreach (var ek in g.Ekler)
        {
            var uzanti = Path.GetExtension(ek.DosyaYolu).ToLowerInvariant();
            if (uzanti is ".png" or ".jpg" or ".jpeg" && dosyalar.VarMi(ek.DosyaYolu))
            {
                col.Item().PaddingTop(8).AlignCenter().MaxHeight(8, Unit.Centimetre).Image(dosyalar.TamYol(ek.DosyaYolu)).FitArea();
                col.Item().PaddingBottom(6).AlignCenter().Text(ek.Aciklama ?? ek.DosyaAdi).Italic().FontSize(10);
            }
            else
                col.Item().PaddingBottom(4).Text($"Ek: {ek.Aciklama ?? ek.DosyaAdi}").FontSize(9.5f).FontColor(Colors.Grey.Darken2);
        }
    });

    private static IEnumerable<string> Paragraflar(string metin) =>
        metin.Replace("\r\n", "\n").Split("\n\n", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // Rapor Sayfası şablonunun alt onay kutusu; e-imzalı günlerde imzalayanın kimliği ve doğrulama kodu yazılır
    private static void OnayKutusu(IContainer c, ElektronikImza? imza, IsyeriSorumlusu? sorumlu, string? site) => c.Table(t =>
    {
        t.ColumnsDefinition(k => k.RelativeColumn());
        t.Cell().Border(1).Padding(4).AlignCenter().Text("STAJ SORUMLUSU").FontFamily(Baslik, Yedek).Bold();
        t.Cell().Border(1).Height(2.6f, Unit.Centimetre).Padding(4).AlignCenter().AlignMiddle().Column(col =>
        {
            col.Item().AlignCenter().Text("Onay (İmza & Kaşe)").FontFamily(Baslik, Yedek).FontColor(Colors.Grey.Medium);
            if (imza is null) return;
            var unvan = string.IsNullOrEmpty(sorumlu?.Unvan) ? "" : $", {sorumlu.Unvan}";
            col.Item().PaddingTop(4).AlignCenter().Text(t2 =>
            {
                t2.AlignCenter();
                t2.DefaultTextStyle(x => x.FontSize(8.5f).FontColor("#0b3d1f"));
                t2.Line("İş yeri tarafından incelendi ve onaylandı.").Bold();
                t2.Line($"e-İmza: {sorumlu?.Kullanici.AdSoyad}{unvan} · {imza.ImzaTarihi:dd.MM.yyyy HH:mm}");
                t2.Span("İmza kodu: ");
                t2.Span(imza.KisaKod).Bold().FontSize(10);
                t2.Span($" · Doğrulama: {site}/EImza/Dogrula?kod={imza.KisaKod}");
            });
        });
        t.Cell().Border(1).Padding(4).AlignCenter()
            .Text(imza is null ? "........ / ……. / 20….." : imza.ImzaTarihi.ToString("dd / MM / yyyy")).FontFamily(Baslik, Yedek);
    });
}
