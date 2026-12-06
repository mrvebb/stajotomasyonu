using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace StajOtomasyonu.Web.Services;

public static class Dogrulama
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    // Baştaki/sondaki boşlukları atar, aradaki birden fazla boşluğu teke indirir (kurum adları vb.)
    public static string BosluklariSadelestir(string? metin) =>
        Regex.Replace((metin ?? "").Trim(), @"\s+", " ");

    // Yazım standardı: kişi adları "Ahmet Yılmaz" biçiminde (Türkçe kurallarla; "İNAN" -> "İnan", "ışık" -> "Işık").
    // Tireli adlarda her parça büyük harfle başlar: "ayşe-nur" -> "Ayşe-Nur".
    public static string AdDuzelt(string? ad)
    {
        var sade = BosluklariSadelestir(ad);
        var sb = new StringBuilder(sade.Length);
        var basta = true;
        foreach (var c in sade)
        {
            sb.Append(basta ? char.ToUpper(c, Tr) : char.ToLower(c, Tr));
            basta = c is ' ' or '-';
        }
        return sb.ToString();
    }

    // Ad standardı kişi hesaplarına uygulanır; KPTO ve Bölüm Başkanlığı birim hesaplarının adı olduğu gibi kalır
    public static bool KisiRoluMu(Models.Enums.Rol rol) =>
        rol is Models.Enums.Rol.Ogrenci or Models.Enums.Rol.Komisyon or Models.Enums.Rol.IsyeriSorumlusu;

    // T.C. Kimlik No algoritması: 11 hane, ilk hane 0 olamaz,
    // 10. hane = ((tek sıralı toplam * 7) - çift sıralı toplam) mod 10,
    // 11. hane = ilk 10 hanenin toplamı mod 10
    public static bool TcknGecerliMi(string? tckn)
    {
        if (tckn is null || tckn.Length != 11 || !tckn.All(char.IsAsciiDigit) || tckn[0] == '0')
            return false;
        var d = tckn.Select(c => c - '0').ToArray();
        var tek = d[0] + d[2] + d[4] + d[6] + d[8];
        var cift = d[1] + d[3] + d[5] + d[7];
        var h10 = ((tek * 7 - cift) % 10 + 10) % 10;
        var h11 = d.Take(10).Sum() % 10;
        return d[9] == h10 && d[10] == h11;
    }

    // İlk 9 haneden geçerli bir TCKN üretir (demo verisi için)
    public static string TcknTamamla(string ilk9)
    {
        var d = ilk9.Select(c => c - '0').ToList();
        var tek = d[0] + d[2] + d[4] + d[6] + d[8];
        var cift = d[1] + d[3] + d[5] + d[7];
        d.Add(((tek * 7 - cift) % 10 + 10) % 10);
        d.Add(d.Sum() % 10);
        return string.Concat(d);
    }

    // Selçuk Üniversitesi öğrenci e-postası: öğrenci numarası + @ogr.selcuk.edu.tr
    public const string OgrenciEpostaAlani = "ogr.selcuk.edu.tr";
    public static string OgrenciEpostasi(string ogrenciNo) => $"{ogrenciNo.Trim()}@{OgrenciEpostaAlani}";

    // Öğrenci numarası 9 hanelidir: ilk 2 hane giriş yılı (ör. 24 = 2024), ardından bölüm kodu (3301), sonra sıra numarası.
    // Giriş yılı serbesttir; yalnızca bölüm kodu kontrol edilir (Sistem Ayarları'ndan değiştirilebilir).
    public const string VarsayilanBolumKodu = "3301";
    public const int OgrenciNoUzunlugu = 9;
    private const int GirisYiliHanesi = 2;

    // Hata mesajlarındaki örnek numara: bu yılın girişi, bölüm kodu, 001
    public static string OrnekOgrenciNo(string bolumKodu) =>
        $"{DateTime.Today.Year % 100:00}{bolumKodu}".PadRight(OgrenciNoUzunlugu - 1, '0') + "1";

    public static string? OgrenciNoHatasi(string? no, string bolumKodu)
    {
        no = no?.Trim();
        if (string.IsNullOrEmpty(no) || no.Length != OgrenciNoUzunlugu || !no.All(char.IsAsciiDigit))
            return $"Öğrenci numarası {OgrenciNoUzunlugu} haneli olmalı ve yalnızca rakam içermelidir.";
        if (string.CompareOrdinal(no, GirisYiliHanesi, bolumKodu, 0, bolumKodu.Length) != 0)
            return $"Bölümümüzün öğrenci numaralarında giriş yılından sonra {bolumKodu} gelir (ör. {OrnekOgrenciNo(bolumKodu)}).";
        return null;
    }

    // Şifre kuralı: en az 8 karakter, en az bir harf ve bir rakam
    public static string? SifreHatasi(string? sifre)
    {
        if (string.IsNullOrEmpty(sifre) || sifre.Length < 8) return "Şifre en az 8 karakter olmalıdır.";
        if (!sifre.Any(char.IsLetter) || !sifre.Any(char.IsDigit)) return "Şifre en az bir harf ve bir rakam içermelidir.";
        return null;
    }

    // Komisyonun sıfırladığı hesaplar için geçici şifre (karışabilecek 0/O, 1/l harfleri yok)
    public static string GeciciSifreUret()
    {
        const string harfler = "abcdefghjkmnpqrstuvwxyzABCDEFGHJKLMNPQRSTUVWXYZ";
        const string rakamlar = "23456789";
        var parca = new char[6];
        for (var i = 0; i < parca.Length; i++)
            parca[i] = harfler[RandomNumberGenerator.GetInt32(harfler.Length)];
        return $"Staj-{new string(parca)}{rakamlar[RandomNumberGenerator.GetInt32(rakamlar.Length)]}{rakamlar[RandomNumberGenerator.GetInt32(rakamlar.Length)]}";
    }

    // Departman karşılaştırması: büyük/küçük harf ve fazla boşluk farkı yok sayılır
    public static string Normalize(string? metin) =>
        string.Join(' ', (metin ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToLower(new System.Globalization.CultureInfo("tr-TR"));
}
