using System.Security.Cryptography;
using System.Text;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// İşyeri sorumlusunun elektronik onayı (e-imza).
//
// Nasıl çalışır?
// 1) Sorumlu onay verirken e-imza şifresini girer (oturumu açık bırakılmış bir bilgisayarda
//    başkasının onun yerine onay vermesini engeller). Şimdilik tüm sorumlular için ortak şifre
//    appsettings.json "EImza:Sifre" değeridir (varsayılan 123).
// 2) Onaylanan içeriğin (günlük özet + yüklenen rapor sayfası dosyası) SHA-256 özeti alınır.
// 3) Özet; sorumlu, kayıt ve zaman bilgisiyle birlikte sunucunun gizli anahtarıyla HMAC-SHA256
//    ile imzalanır. Gizli anahtar veritabanında değil, ayrı bir dosyada tutulur; bu yüzden
//    veritabanına erişen biri de geçerli bir imza üretemez.
// 4) Doğrulama sayfası imzayı yeniden hesaplar ve içeriğin imzadan sonra değişip değişmediğini gösterir.
//
// Not: Bu, sistem içi bir elektronik onaydır; 5070 sayılı Kanun kapsamındaki nitelikli
// elektronik imza (e-imza kartı) değildir.
public class EImzaServisi(IConfiguration config, IWebHostEnvironment env, DosyaServisi dosyalar)
{
    private readonly Lazy<byte[]> anahtar = new(() => AnahtarYukle(config, env));

    private string EImzaSifresi => config["EImza:Sifre"] is { Length: > 0 } s ? s : "123";

    // Girilen e-imza şifresi doğru mu? Karşılaştırma sabit sürelidir (zamanlamadan tahmin edilemez).
    public bool SifreDogruMu(string? sifre) =>
        !string.IsNullOrEmpty(sifre)
        && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sifre), Encoding.UTF8.GetBytes(EImzaSifresi));

    public ElektronikImza Imzala(ImzaBelgeTuru tur, int kayitId, int sorumluId, int kullaniciId, string icerikOzeti,
        string? ip = null, string? tarayici = null, DateTime? tarih = null)
    {
        // Veritabanında hassasiyet kaybı olmasın diye saniyeye yuvarlanır
        var t = tarih ?? DateTime.Now;
        t = new DateTime(t.Year, t.Month, t.Day, t.Hour, t.Minute, t.Second, t.Kind);

        var deger = ImzaHesapla(tur, kayitId, sorumluId, kullaniciId, t, icerikOzeti);
        return new ElektronikImza
        {
            BelgeTuru = tur, KayitID = kayitId, SorumluID = sorumluId, KullaniciID = kullaniciId, ImzaTarihi = t,
            IcerikOzeti = icerikOzeti, ImzaDegeri = deger, KisaKod = KisaKodYap(deger),
            IpAdresi = ip?[..Math.Min(45, ip.Length)], TarayiciBilgisi = tarayici?[..Math.Min(300, tarayici.Length)]
        };
    }

    // İmza kaydı değiştirilmemiş mi? (anahtar olmadan aynı değer üretilemez)
    public bool ImzaGecerliMi(ElektronikImza i) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.ASCII.GetBytes(ImzaHesapla(i.BelgeTuru, i.KayitID, i.SorumluID, i.KullaniciID, i.ImzaTarihi, i.IcerikOzeti)),
            Encoding.ASCII.GetBytes(i.ImzaDegeri));

    // Defter gününün imzalanan içeriği: tarih, konu, özet, devam durumu ve rapor sayfası dosyasının özeti
    public string DefterGunuOzeti(StajDefteriGunu g)
    {
        var dosyaOzeti = "-";
        if (g.SayfaDosyaYolu is { } yol && dosyalar.VarMi(yol))
        {
            using var akis = File.OpenRead(dosyalar.TamYol(yol));
            dosyaOzeti = Convert.ToHexString(SHA256.HashData(akis));
        }
        return Ozet($"{g.BasvuruID}|{g.Tarih:yyyy-MM-dd}|{g.CalismaKonusu}|{g.Icerik}|{g.DevamDurumu}|{dosyaOzeti}");
    }

    public static string Form4Ozeti(IsyeriDegerlendirmesi d) =>
        Ozet($"{d.BasvuruID}|{d.IseIlgiVeIstek}|{d.Sorumluluk}|{d.MeslekiBilgi}|{d.CalismaHizi}|{d.IletisimVeUyum}|{d.DevamDuzeni}|{d.DevamYeterliMi}|{d.GenelSonuc}|{d.Gorus}");

    public static string KoduDuzenle(string? kod) =>
        new string((kod ?? "").ToUpperInvariant().Where(char.IsAsciiHexDigit).ToArray()) is { Length: 16 } k
            ? $"{k[..4]}-{k[4..8]}-{k[8..12]}-{k[12..]}"
            : "";

    private string ImzaHesapla(ImzaBelgeTuru tur, int kayitId, int sorumluId, int kullaniciId, DateTime tarih, string icerikOzeti)
    {
        var veri = $"{tur}|{kayitId}|{sorumluId}|{kullaniciId}|{tarih:yyyy-MM-ddTHH:mm:ss}|{icerikOzeti}";
        return Convert.ToHexString(HMACSHA256.HashData(anahtar.Value, Encoding.UTF8.GetBytes(veri)));
    }

    private static string Ozet(string metin) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(metin)));

    private static string KisaKodYap(string deger) => $"{deger[..4]}-{deger[4..8]}-{deger[8..12]}-{deger[12..16]}";

    // Anahtar: önce yapılandırmadan (EImza:Anahtar, base64), yoksa anahtar klasöründeki dosyadan okunur;
    // dosya yoksa bir kez rastgele üretilip kaydedilir. Docker'da bu klasör kalıcı bir volume'dur.
    private static byte[] AnahtarYukle(IConfiguration config, IWebHostEnvironment env)
    {
        if (config["EImza:Anahtar"] is { Length: > 0 } b64)
            return Convert.FromBase64String(b64);

        var klasor = config["AnahtarKlasoru"] is { Length: > 0 } k ? k : Path.Combine(env.ContentRootPath, "App_Data", "anahtarlar");
        Directory.CreateDirectory(klasor);
        var dosya = Path.Combine(klasor, "eimza.key");
        if (File.Exists(dosya))
            return Convert.FromBase64String(File.ReadAllText(dosya).Trim());

        var yeni = RandomNumberGenerator.GetBytes(32);
        File.WriteAllText(dosya, Convert.ToBase64String(yeni));
        return yeni;
    }
}
