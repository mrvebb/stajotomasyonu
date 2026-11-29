using System.Net;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Services;

public enum KodSonucu { Basarili, Hatali, SuresiDoldu, DenemeHakkiBitti, KodYok }

// Kayıt olan öğrencinin e-postasına gönderilen 6 haneli doğrulama kodu.
// Kod veritabanına açık yazılmaz; şifreler gibi özeti (hash) saklanır.
public class EpostaDogrulama(IPasswordHasher<Kullanici> hasher)
{
    public static readonly TimeSpan Gecerlilik = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan TekrarGonderimBeklemesi = TimeSpan.FromSeconds(60);
    public const int MaxDeneme = 5;
    public const int KodUzunlugu = 6;

    public static string KodUret() => RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

    // Yeni kod üretir ve kullanıcıya yazar (kaydetme çağıran taraftadır). Önceki kod geçersiz olur.
    public string KodOlustur(Kullanici k, DateTime simdi)
    {
        var kod = KodUret();
        k.DogrulamaKoduHash = hasher.HashPassword(k, kod);
        k.DogrulamaKoduSonGecerlilik = simdi.Add(Gecerlilik);
        k.DogrulamaKoduGonderimTarihi = simdi;
        k.DogrulamaDenemeSayisi = 0;
        return kod;
    }

    // Yeni kod istenebilmesi için kalan saniye (0: hemen gönderilebilir)
    public static int BeklemeSaniyesi(Kullanici k, DateTime simdi) =>
        k.DogrulamaKoduGonderimTarihi is DateTime son && simdi < son.Add(TekrarGonderimBeklemesi)
            ? (int)Math.Ceiling((son.Add(TekrarGonderimBeklemesi) - simdi).TotalSeconds)
            : 0;

    public KodSonucu Dogrula(Kullanici k, string? girilen, DateTime simdi)
    {
        if (k.DogrulamaKoduHash is null) return KodSonucu.KodYok;
        if (k.DogrulamaDenemeSayisi >= MaxDeneme) return KodSonucu.DenemeHakkiBitti;
        if (simdi > k.DogrulamaKoduSonGecerlilik) return KodSonucu.SuresiDoldu;

        // "123 456" gibi boşluklu yazımlar da kabul edilir
        var kod = new string((girilen ?? "").Where(char.IsAsciiDigit).ToArray());
        k.DogrulamaDenemeSayisi++;
        if (kod.Length != KodUzunlugu || hasher.VerifyHashedPassword(k, k.DogrulamaKoduHash, kod) == PasswordVerificationResult.Failed)
            return k.DogrulamaDenemeSayisi >= MaxDeneme ? KodSonucu.DenemeHakkiBitti : KodSonucu.Hatali;

        k.EpostaDogrulandiMi = true;
        k.DogrulamaKoduHash = null;
        k.DogrulamaKoduSonGecerlilik = null;
        k.DogrulamaDenemeSayisi = 0;
        return KodSonucu.Basarili;
    }

    public static (string Konu, string Metin, string Html) KodEpostasi(string adSoyad, string kod) =>
        Eposta(adSoyad, kod, $"Staj Otomasyonu doğrulama kodunuz: {kod}",
            "Selçuk Üniversitesi Elektrik-Elektronik Mühendisliği Staj Otomasyonu kaydınızı tamamlamak için doğrulama kodunuz:",
            "Kaydınızı tamamlamak için aşağıdaki kodu doğrulama sayfasına giriniz:",
            "Bu kaydı siz başlatmadıysanız bu e-postayı dikkate almayınız.");

    public static (string Konu, string Metin, string Html) SifirlamaEpostasi(string adSoyad, string kod) =>
        Eposta(adSoyad, kod, $"Staj Otomasyonu şifre sıfırlama kodunuz: {kod}",
            "Selçuk Üniversitesi Elektrik-Elektronik Mühendisliği Staj Otomasyonu şifrenizi sıfırlamak için kodunuz:",
            "Şifrenizi sıfırlamak için aşağıdaki kodu şifre sıfırlama sayfasına giriniz:",
            "Şifre sıfırlamayı siz istemediyseniz bu e-postayı dikkate almayınız; şifreniz değişmez.");

    // İşyeri sorumlusunun defter günü / Form 4 onayı için gönderilen kod
    public static (string Konu, string Metin, string Html) OnayKoduEpostasi(string adSoyad, string kod) =>
        Eposta(adSoyad, kod, $"Staj Otomasyonu onay doğrulama kodunuz: {kod}",
            "Selçuk Üniversitesi Elektrik-Elektronik Mühendisliği Staj Otomasyonu'nda staj defteri / değerlendirme onayınızı tamamlamak için doğrulama kodunuz:",
            "Onayınızı tamamlamak için aşağıdaki kodu onay ekranındaki \"Doğrulama kodu\" alanına giriniz:",
            "Bu onayı siz başlatmadıysanız kodu kimseyle paylaşmayınız ve şifrenizi değiştiriniz.",
            OnayKoduServisi.Gecerlilik);

    private static (string Konu, string Metin, string Html) Eposta(string adSoyad, string kod, string konu, string metinGiris, string htmlGiris, string uyari,
        TimeSpan? gecerlilik = null)
    {
        var dakika = (int)(gecerlilik ?? Gecerlilik).TotalMinutes;
        var metin = $"""
            Merhaba {adSoyad},

            {metinGiris}

                {kod}

            Kod {dakika} dakika geçerlidir. {uyari}
            """;
        var ad = WebUtility.HtmlEncode(adSoyad);
        var html = $"""
            <div style="font-family:Segoe UI,Arial,sans-serif;max-width:480px;margin:auto;color:#2b2f38">
              <div style="background:#0f1e45;color:#fff;padding:16px 20px;border-radius:12px 12px 0 0;font-weight:600">Staj Otomasyonu · Selçuk Üniversitesi</div>
              <div style="border:1px solid #e6e9ef;border-top:0;padding:20px;border-radius:0 0 12px 12px">
                <p>Merhaba {ad},</p>
                <p>{htmlGiris}</p>
                <p style="font-size:30px;font-weight:700;letter-spacing:8px;text-align:center;background:#f4f6f9;border-radius:10px;padding:14px 0;margin:20px 0">{kod}</p>
                <p style="color:#6b7280;font-size:13px">Kod {dakika} dakika geçerlidir. {uyari}</p>
              </div>
            </div>
            """;
        return (konu, metin, html);
    }
}
