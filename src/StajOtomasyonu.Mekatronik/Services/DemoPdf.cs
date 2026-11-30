using System.Text;

namespace StajOtomasyonu.Web.Services;

// Demo verisindeki evraklar için tek sayfalık basit PDF dosyası üretir.
// (Gerçek kullanımda öğrenciler taranmış belgelerini yükler.)
public static class DemoPdf
{
    public static byte[] Olustur(params string[] satirlar)
    {
        // Standart PDF yazı tipi yalnızca ASCII karakterleri güvenle gösterir
        static string Ascii(string s) => new string(s
            .Replace('ç', 'c').Replace('Ç', 'C').Replace('ğ', 'g').Replace('Ğ', 'G').Replace('ı', 'i').Replace('İ', 'I')
            .Replace('ö', 'o').Replace('Ö', 'O').Replace('ş', 's').Replace('Ş', 'S').Replace('ü', 'u').Replace('Ü', 'U')
            .Where(c => c < 128).ToArray())
            .Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)");

        var icerik = new StringBuilder("BT /F1 20 Tf 60 770 Td ");
        for (var i = 0; i < satirlar.Length; i++)
        {
            if (i == 1) icerik.Append("/F1 12 Tf ");
            icerik.Append($"({Ascii(satirlar[i])}) Tj 0 -{(i == 0 ? 36 : 20)} Td ");
        }
        icerik.Append("ET");

        var nesneler = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Contents 4 0 R /Resources << /Font << /F1 5 0 R >> >> >>",
            $"<< /Length {icerik.Length} >>\nstream\n{icerik}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        };

        var pdf = new StringBuilder("%PDF-1.4\n");
        var konumlar = new List<int>();
        for (var i = 0; i < nesneler.Length; i++)
        {
            konumlar.Add(pdf.Length);
            pdf.Append($"{i + 1} 0 obj\n{nesneler[i]}\nendobj\n");
        }
        var xref = pdf.Length;
        pdf.Append($"xref\n0 {nesneler.Length + 1}\n0000000000 65535 f \n");
        foreach (var k in konumlar)
            pdf.Append($"{k:D10} 00000 n \n");
        pdf.Append($"trailer\n<< /Size {nesneler.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }
}
