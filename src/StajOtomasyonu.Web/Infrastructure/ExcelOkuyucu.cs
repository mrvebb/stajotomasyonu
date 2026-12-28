using System.Globalization;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;

namespace StajOtomasyonu.Web.Infrastructure;

// Ek kütüphane gerektirmeden Excel (.xlsx) dosyasının ilk sayfasını okur; her hücre metin olarak döner.
public static class ExcelOkuyucu
{
    private const int EnFazlaSutun = 50;
    private const long EnFazlaParcaBoyutu = 50L * 1024 * 1024; // sıkıştırılmış zararlı dosyalara karşı

    private static readonly XNamespace Ns = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";

    public record Satir(int No, string[] Hucreler);

    // Dosya geçerli bir .xlsx değilse InvalidDataException fırlatır
    public static List<Satir> Oku(Stream akis, int enFazlaSatir)
    {
        try
        {
            using var zip = new ZipArchive(akis, ZipArchiveMode.Read);
            var metinler = zip.GetEntry("xl/sharedStrings.xml") is { } paylasilan
                ? Yukle(paylasilan).Root!.Elements(Ns + "si").Select(Metin).ToList()
                : [];

            var satirlar = new List<Satir>();
            var satirNo = 0;
            foreach (var satir in Yukle(IlkSayfa(zip)).Descendants(Ns + "row"))
            {
                satirNo = (int?)satir.Attribute("r") ?? satirNo + 1;
                var hucreler = new List<string>();
                var sira = 0;
                foreach (var c in satir.Elements(Ns + "c"))
                {
                    if ((string?)c.Attribute("r") is { } adres) sira = SutunNo(adres);
                    if (sira >= EnFazlaSutun) break;
                    while (hucreler.Count <= sira) hucreler.Add("");
                    hucreler[sira++] = Deger(c, metinler).Trim();
                }
                if (hucreler.All(h => h.Length == 0)) continue;
                if (satirlar.Count >= enFazlaSatir)
                    throw new InvalidDataException($"Dosyada en fazla {enFazlaSatir} dolu satır olabilir.");
                satirlar.Add(new Satir(satirNo, [.. hucreler]));
            }
            return satirlar;
        }
        catch (Exception ex) when (ex is XmlException or FormatException or OverflowException or ArgumentException or NullReferenceException)
        {
            throw new InvalidDataException("Excel dosyası okunamadı; dosya bozuk olabilir.", ex);
        }
    }

    // Çalışma kitabındaki ilk sayfa (dosya adı her zaman sheet1.xml olmayabilir)
    private static ZipArchiveEntry IlkSayfa(ZipArchive zip)
    {
        if (zip.GetEntry("xl/workbook.xml") is { } kitap && zip.GetEntry("xl/_rels/workbook.xml.rels") is { } iliskiler
            && (string?)Yukle(kitap).Descendants(Ns + "sheet").FirstOrDefault()?.Attribute(Rel + "id") is { } id
            && (string?)Yukle(iliskiler).Root!.Elements().FirstOrDefault(e => (string?)e.Attribute("Id") == id)?.Attribute("Target") is { } hedef
            && zip.GetEntry(hedef.StartsWith('/') ? hedef[1..] : "xl/" + hedef) is { } sayfa)
            return sayfa;
        return zip.GetEntry("xl/worksheets/sheet1.xml") ?? throw new InvalidDataException("Dosyada çalışma sayfası bulunamadı.");
    }

    private static XDocument Yukle(ZipArchiveEntry parca)
    {
        if (parca.Length > EnFazlaParcaBoyutu) throw new InvalidDataException("Excel dosyasının içeriği çok büyük.");
        using var akis = parca.Open();
        using var okuyucu = XmlReader.Create(akis, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = EnFazlaParcaBoyutu
        });
        return XDocument.Load(okuyucu);
    }

    private static string Deger(XElement c, List<string> metinler)
    {
        var v = (string?)c.Element(Ns + "v") ?? "";
        switch ((string?)c.Attribute("t"))
        {
            case "s": return metinler[int.Parse(v, CultureInfo.InvariantCulture)];
            case "inlineStr": return c.Element(Ns + "is") is { } metin ? Metin(metin) : "";
            case "str" or "b" or "e": return v;
            default:
                // Sayı: öğrenci no / T.C. gibi uzun sayılar 2.33E+08 biçiminde saklanmış olabilir
                return decimal.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d)
                    ? d.ToString("0.##########", CultureInfo.InvariantCulture) : v;
        }
    }

    // Biçimli metin birden fazla parçadan oluşabilir; fonetik (rPh) parçaları alınmaz
    private static string Metin(XElement e) =>
        string.Concat(e.Descendants(Ns + "t").Where(t => t.Parent!.Name != Ns + "rPh").Select(t => t.Value));

    // "C12" → 2
    private static int SutunNo(string adres)
    {
        var n = 0;
        foreach (var ch in adres.TakeWhile(char.IsAsciiLetterUpper)) n = checked(n * 26 + (ch - 'A' + 1));
        return n - 1;
    }
}
