using System.Globalization;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Services;

// Excel'deki bir öğrenci satırı. Hatalar boşsa satır eklenmeye uygundur.
public class OgrenciSatiri
{
    public int SatirNo { get; init; }
    public string OgrenciNo { get; init; } = "";
    public string Ad { get; init; } = "";
    public string Soyad { get; init; } = "";
    public string TCKN { get; init; } = "";
    public byte Sinif { get; init; }
    public byte TamamlananYariyil { get; init; }
    public string? Telefon { get; init; }
    public List<string> Hatalar { get; } = [];
}

// Komisyonun yüklediği Excel listesinin çözümlenmesi (veritabanından bağımsız kurallar)
public static class OgrenciAktarimi
{
    public const int EnFazlaOgrenci = 1000;
    public static readonly string[] SablonBasliklari = ["Öğrenci No", "Ad", "Soyad", "T.C. Kimlik No", "Sınıf", "Tamamlanan Yarıyıl", "Telefon"];

    private static readonly Dictionary<string, string> Basliklar = new()
    {
        // Anahtarlarda ı → i yazılır (bkz. Alan)
        ["öğrencino"] = "no", ["öğrencinumarasi"] = "no", ["öğrencinum"] = "no", ["numara"] = "no", ["okulno"] = "no", ["no"] = "no",
        ["ad"] = "ad", ["adi"] = "ad", ["isim"] = "ad",
        ["soyad"] = "soyad", ["soyadi"] = "soyad", ["soyisim"] = "soyad",
        ["adsoyad"] = "adsoyad", ["adisoyadi"] = "adsoyad", ["öğrenciadisoyadi"] = "adsoyad", ["isimsoyisim"] = "adsoyad",
        ["tckimlikno"] = "tc", ["tckimliknumarasi"] = "tc", ["tckn"] = "tc", ["tcno"] = "tc", ["tc"] = "tc", ["kimlikno"] = "tc",
        ["sinif"] = "sinif", ["sinifi"] = "sinif",
        ["tamamlananyariyil"] = "yariyil", ["yariyil"] = "yariyil",
        ["telefon"] = "telefon", ["telefonno"] = "telefon", ["cep"] = "telefon", ["ceptelefonu"] = "telefon", ["gsm"] = "telefon",
    };

    public static List<OgrenciSatiri> Coz(Stream dosya, string bolumKodu)
    {
        var tablo = ExcelOkuyucu.Oku(dosya, EnFazlaOgrenci + 20);

        // Başlık satırı ilk 20 satırda aranır (üstte rapor adı vb. olabilir)
        var baslikSirasi = tablo.Take(20).ToList().FindIndex(s =>
        {
            var alanlar = s.Hucreler.Select(Alan).ToList();
            return alanlar.Contains("no") && (alanlar.Contains("ad") || alanlar.Contains("adsoyad"));
        });
        if (baslikSirasi < 0)
            throw new InvalidDataException("Başlık satırı bulunamadı. Dosyada en az \"Öğrenci No\" ve \"Ad\" sütunları olmalıdır; örnek şablonu kullanınız.");

        var sutunlar = new Dictionary<string, int>();
        var basliklar = tablo[baslikSirasi].Hucreler;
        for (var i = 0; i < basliklar.Length; i++)
            if (Alan(basliklar[i]) is { } alan) sutunlar.TryAdd(alan, i);

        var eksik = new List<string>();
        if (!sutunlar.ContainsKey("soyad") && !sutunlar.ContainsKey("adsoyad")) eksik.Add("Soyad");
        if (!sutunlar.ContainsKey("tc")) eksik.Add("T.C. Kimlik No");
        if (!sutunlar.ContainsKey("sinif")) eksik.Add("Sınıf");
        if (eksik.Count > 0) throw new InvalidDataException($"Dosyada eksik sütun var: {string.Join(", ", eksik)}.");

        var sonuc = new List<OgrenciSatiri>();
        var numaralar = new HashSet<string>();
        var kimlikler = new HashSet<string>();
        foreach (var satir in tablo.Skip(baslikSirasi + 1))
        {
            string Al(string alan) => sutunlar.TryGetValue(alan, out var i) && i < satir.Hucreler.Length ? satir.Hucreler[i] : "";

            var (ad, soyad) = (Al("ad"), Al("soyad"));
            if (sutunlar.ContainsKey("adsoyad") && (ad.Length == 0 || soyad.Length == 0))
            {
                var parcalar = Dogrulama.BosluklariSadelestir(Al("adsoyad")).Split(' ');
                (ad, soyad) = (string.Join(' ', parcalar[..^1]), parcalar[^1]);
            }

            var sinifMetni = Al("sinif");
            var sinif = sinifMetni.Length > 0 && sinifMetni[0] is >= '1' and <= '4' && (sinifMetni.Length == 1 || !char.IsAsciiDigit(sinifMetni[1]))
                ? (byte)(sinifMetni[0] - '0') : (byte)0;
            var yariyilMetni = Al("yariyil");
            var yariyilGecerli = byte.TryParse(yariyilMetni, NumberStyles.None, CultureInfo.InvariantCulture, out var yariyil) && yariyil <= 14;
            var telefon = Al("telefon");

            var o = new OgrenciSatiri
            {
                SatirNo = satir.No, OgrenciNo = Al("no"), Ad = Dogrulama.AdDuzelt(ad), Soyad = Dogrulama.AdDuzelt(soyad), TCKN = Al("tc"),
                Sinif = sinif, TamamlananYariyil = yariyilMetni.Length == 0 ? Ogrenci.SiniftanYariyil(sinif) : yariyil,
                Telefon = telefon.Length == 0 ? null : telefon
            };
            if (Dogrulama.OgrenciNoHatasi(o.OgrenciNo, bolumKodu) is { } noHatasi) o.Hatalar.Add(noHatasi);
            else if (!numaralar.Add(o.OgrenciNo)) o.Hatalar.Add("Bu öğrenci numarası dosyada birden fazla kez geçiyor.");
            if (o.Ad.Length is 0 or > 50) o.Hatalar.Add("Ad boş veya 50 karakterden uzun.");
            if (o.Soyad.Length is 0 or > 50) o.Hatalar.Add("Soyad boş veya 50 karakterden uzun.");
            if (!Dogrulama.TcknGecerliMi(o.TCKN)) o.Hatalar.Add("T.C. Kimlik No geçersiz.");
            else if (!kimlikler.Add(o.TCKN)) o.Hatalar.Add("Bu T.C. Kimlik No dosyada birden fazla kez geçiyor.");
            if (sinif == 0) o.Hatalar.Add("Sınıf 1-4 arasında olmalıdır.");
            if (yariyilMetni.Length > 0 && !yariyilGecerli) o.Hatalar.Add("Tamamlanan yarıyıl 0-14 arasında olmalıdır.");
            if (telefon.Length > 20) o.Hatalar.Add("Telefon en fazla 20 karakter olabilir.");
            sonuc.Add(o);
        }
        if (sonuc.Count == 0) throw new InvalidDataException("Dosyada başlık satırının altında öğrenci yok.");
        if (sonuc.Count > EnFazlaOgrenci) throw new InvalidDataException($"Tek seferde en fazla {EnFazlaOgrenci} öğrenci eklenebilir.");
        return sonuc;
    }

    // Başlıklar büyük/küçük harf, boşluk ve noktalama farkı gözetilmeden eşleştirilir ("T.C. KİMLİK NO" = "Tc Kimlik No")
    private static string? Alan(string baslik)
    {
        var sade = new string(baslik.ToLower(CultureInfo.GetCultureInfo("tr-TR")).Where(char.IsLetter).ToArray()).Replace('ı', 'i');
        return Basliklar.GetValueOrDefault(sade);
    }
}
