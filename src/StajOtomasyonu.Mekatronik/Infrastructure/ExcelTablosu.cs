using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace StajOtomasyonu.Web.Infrastructure;

// Ek kütüphane gerektirmeden tek sayfalık Excel (.xlsx) dosyası üretir.
// CSV'den farkı: öğrenci no / T.C. gibi değerler metin kalır (2,33E+08 olmaz), tarihler gerçek tarih hücresidir
// ve sütun genişlikleri içeriğe göre ayarlanır (#### görünmez).
// Hücre türü değerden belirlenir: string → metin, DateOnly/DateTime → tarih, sayılar → sayı, bool → Evet/Hayır, null → boş.
public class ExcelTablosu(string sayfaAdi)
{
    public const string IcerikTipi = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    private enum Stil { Normal = 0, Baslik = 1, Tarih = 2, TarihSaat = 3, Ondalik = 4, Kalin = 5 }
    private record Satir(object?[] Hucreler, Stil? Zorunlu, bool GenisligeSayilir);

    private readonly List<Satir> satirlar = [];

    // Tablonun üstündeki açıklama satırı (ör. rapor adı ve tarihi); sütun genişliğini etkilemez
    public ExcelTablosu Aciklama(string metin) { satirlar.Add(new([metin], Stil.Kalin, false)); return this; }

    public ExcelTablosu Basliklar(params string[] basliklar) { satirlar.Add(new(basliklar, Stil.Baslik, true)); return this; }

    public ExcelTablosu Ekle(params object?[] hucreler) { satirlar.Add(new(hucreler, null, true)); return this; }

    // Toplam satırı gibi kalın gösterilecek veri satırı
    public ExcelTablosu KalinEkle(params object?[] hucreler) { satirlar.Add(new(hucreler, Stil.Kalin, true)); return this; }

    public ExcelTablosu BosSatir() { satirlar.Add(new([], null, false)); return this; }

    public byte[] Olustur()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            Yaz(zip, "[Content_Types].xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types">
                <Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/>
                <Default Extension="xml" ContentType="application/xml"/>
                <Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/>
                <Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/>
                <Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/>
                </Types>
                """);
            Yaz(zip, "_rels/.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/>
                </Relationships>
                """);
            Yaz(zip, "xl/workbook.xml", $"""
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships">
                <sheets><sheet name="{Kacis(SayfaAdi())}" sheetId="1" r:id="rId1"/></sheets>
                </workbook>
                """);
            Yaz(zip, "xl/_rels/workbook.xml.rels", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships">
                <Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/>
                <Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/>
                </Relationships>
                """);
            Yaz(zip, "xl/styles.xml", """
                <?xml version="1.0" encoding="UTF-8" standalone="yes"?>
                <styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">
                <numFmts count="3"><numFmt numFmtId="164" formatCode="dd.mm.yyyy"/><numFmt numFmtId="165" formatCode="dd.mm.yyyy hh:mm"/><numFmt numFmtId="166" formatCode="0.0"/></numFmts>
                <fonts count="2"><font><sz val="11"/><name val="Calibri"/></font><font><b/><sz val="11"/><name val="Calibri"/></font></fonts>
                <fills count="3"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill><fill><patternFill patternType="solid"><fgColor rgb="FFE3E9F4"/><bgColor indexed="64"/></patternFill></fill></fills>
                <borders count="1"><border><left/><right/><top/><bottom/><diagonal/></border></borders>
                <cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs>
                <cellXfs count="6">
                <xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/>
                <xf numFmtId="0" fontId="1" fillId="2" borderId="0" xfId="0" applyFont="1" applyFill="1"/>
                <xf numFmtId="164" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                <xf numFmtId="165" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                <xf numFmtId="166" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/>
                <xf numFmtId="0" fontId="1" fillId="0" borderId="0" xfId="0" applyFont="1"/>
                </cellXfs>
                <cellStyles count="1"><cellStyle name="Normal" xfId="0" builtinId="0"/></cellStyles>
                </styleSheet>
                """);
            Yaz(zip, "xl/worksheets/sheet1.xml", SayfaXml());
        }
        return ms.ToArray();
    }

    private string SayfaXml()
    {
        var sb = new StringBuilder();
        sb.Append("""<?xml version="1.0" encoding="UTF-8" standalone="yes"?><worksheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main">""");

        // Sütun genişliği: sütundaki en uzun değer (karakter), 8-60 arası
        var sutunSayisi = satirlar.Count == 0 ? 0 : satirlar.Max(s => s.Hucreler.Length);
        if (sutunSayisi > 0)
        {
            sb.Append("<cols>");
            for (var i = 0; i < sutunSayisi; i++)
            {
                var uzunluk = satirlar.Where(s => s.GenisligeSayilir && i < s.Hucreler.Length).Select(s => Uzunluk(s.Hucreler[i])).DefaultIfEmpty(0).Max();
                var genislik = Math.Clamp(uzunluk + 2, 8, 60);
                sb.Append(CultureInfo.InvariantCulture, $"""<col min="{i + 1}" max="{i + 1}" width="{genislik}" customWidth="1"/>""");
            }
            sb.Append("</cols>");
        }

        sb.Append("<sheetData>");
        for (var r = 0; r < satirlar.Count; r++)
        {
            var satir = satirlar[r];
            sb.Append(CultureInfo.InvariantCulture, $"""<row r="{r + 1}">""");
            for (var c = 0; c < satir.Hucreler.Length; c++)
                Hucre(sb, $"{SutunHarfi(c)}{r + 1}", satir.Hucreler[c], satir.Zorunlu);
            sb.Append("</row>");
        }
        sb.Append("</sheetData></worksheet>");
        return sb.ToString();
    }

    private static void Hucre(StringBuilder sb, string adres, object? deger, Stil? zorunlu)
    {
        if (deger is null || deger is string { Length: 0 }) return;

        string Sayi(double d, Stil varsayilan) =>
            $"""<c r="{adres}" s="{(int)(zorunlu ?? varsayilan)}"><v>{d.ToString("R", CultureInfo.InvariantCulture)}</v></c>""";

        sb.Append(deger switch
        {
            DateOnly t => Sayi(t.ToDateTime(TimeOnly.MinValue).ToOADate(), Stil.Tarih),
            DateTime t => Sayi(t.ToOADate(), t.TimeOfDay == TimeSpan.Zero ? Stil.Tarih : Stil.TarihSaat),
            double d => Sayi(d, Stil.Ondalik),
            float f => Sayi(f, Stil.Ondalik),
            decimal m => Sayi((double)m, Stil.Ondalik),
            int or long or short or byte => Sayi(Convert.ToDouble(deger, CultureInfo.InvariantCulture), Stil.Normal),
            bool b => Metin(b ? "Evet" : "Hayır"),
            _ => Metin(deger.ToString() ?? "")
        });

        string Metin(string m) =>
            $"""<c r="{adres}" t="inlineStr" s="{(int)(zorunlu ?? Stil.Normal)}"><is><t xml:space="preserve">{Kacis(m)}</t></is></c>""";
    }

    private static int Uzunluk(object? deger) => deger switch
    {
        null => 0,
        DateOnly => 10,
        DateTime t => t.TimeOfDay == TimeSpan.Zero ? 10 : 16,
        double d => d.ToString("0.0").Length,
        bool => 5,
        _ => (deger.ToString() ?? "").Split('\n').Max(s => s.Length)
    };

    private static string SutunHarfi(int i)
    {
        var s = "";
        for (i++; i > 0; i = (i - 1) / 26) s = (char)('A' + (i - 1) % 26) + s;
        return s;
    }

    // Excel sayfa adı en fazla 31 karakter olabilir ve : \ / ? * [ ] içeremez
    private string SayfaAdi()
    {
        var ad = new string(sayfaAdi.Where(ch => !":\\/?*[]".Contains(ch)).ToArray()).Trim();
        return ad.Length == 0 ? "Sayfa1" : ad[..Math.Min(31, ad.Length)];
    }

    // XML'de geçersiz kontrol karakterleri atılır, özel karakterler kaçırılır
    private static string Kacis(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s)
        {
            if (ch < 0x20 && ch is not ('\t' or '\n' or '\r')) continue;
            sb.Append(ch switch { '&' => "&amp;", '<' => "&lt;", '>' => "&gt;", '"' => "&quot;", _ => ch.ToString() });
        }
        return sb.ToString();
    }

    private static void Yaz(ZipArchive zip, string ad, string icerik)
    {
        using var w = new StreamWriter(zip.CreateEntry(ad, CompressionLevel.Optimal).Open(), new UTF8Encoding(false));
        w.Write(icerik.Trim());
    }
}
