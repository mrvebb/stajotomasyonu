using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Services;

// İş yeri sorumlusunun onay (e-imza) doğrulama kodu.
//
// 1) Sorumlu "E-postama doğrulama kodu gönder" der; 6 haneli kod üretilir, OnayKodlari tablosuna
//    özeti (hash) ile kaydedilir ve sorumlunun e-postasına gönderilir.
// 2) Sorumlu onay verirken kodu yazar; kod, o sorumluya en son gönderilen kayıtla eşleştirilir.
// 3) Eşleşirse kod kullanılmış sayılır (tek kullanımlık) ve oluşan e-imza kaydı bu koda bağlanır.
//
// Böylece onay, oturumu açık bırakılmış bir bilgisayarda değil, ancak sorumlunun e-postasına erişen kişi tarafından verilebilir.
public class OnayKoduServisi(StajDbContext db, EpostaServisi eposta, IConfiguration config, ILogger<OnayKoduServisi> log)
{
    public static readonly TimeSpan Gecerlilik = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan TekrarGonderimBeklemesi = TimeSpan.FromSeconds(60);
    public const int MaxDeneme = 5;
    public const int KodUzunlugu = 6;

    private static readonly PasswordHasher<OnayKodu> hasher = new();

    public record GonderimSonucu(bool Basarili, string Mesaj, string? DemoKod = null);

    public async Task<GonderimSonucu> GonderAsync(int kullaniciId, string? ip)
    {
        var kullanici = await db.Kullanicilar.FirstAsync(k => k.KullaniciID == kullaniciId);
        var simdi = DateTime.Now;
        var bekleme = BeklemeSaniyesi(await SonKodAsync(kullaniciId), simdi);
        if (bekleme > 0)
            return new(false, $"Kod az önce gönderildi. Yeni kod için {bekleme} saniye bekleyiniz; gelen kod hâlâ geçerlidir.");

        var (kayit, kod) = KodOlustur(kullaniciId, simdi);
        kayit.IpAdresi = ip?[..Math.Min(45, ip.Length)];
        db.OnayKodlari.Add(kayit);
        await db.SaveChangesAsync();

        var (konu, metin, html) = EpostaDogrulama.OnayKoduEpostasi(kullanici.AdSoyad, kod);
        try
        {
            await eposta.GonderAsync(kullanici.Email, konu, metin, html);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Onay kodu e-postası gönderilemedi: {Email}", kullanici.Email);
            return new(false, "Kod e-postası gönderilemedi. Birkaç dakika sonra yeniden deneyiniz.");
        }

        var demoKod = !eposta.SmtpTanimliMi && config.GetValue<bool>("DemoModu") ? kod : null;
        return new(true, $"Doğrulama kodu {kullanici.Email} adresine gönderildi. Kod {(int)Gecerlilik.TotalMinutes} dakika geçerlidir.", demoKod);
    }

    // Sorumlu onaylarında kullanılan sabit sorumlu kodu (appsettings: "SorumluKodu", varsayılan 1234)
    public string SorumluKodu => config["SorumluKodu"] is { Length: > 0 } k ? k : "1234";

    // Girilen kodu sabit sorumlu koduyla karşılaştırır. Eşleşirse onay kaydı (OnayKodlari) oluşturulur
    // ve verilen onay bu kayda bağlanır; böylece kimin hangi anda onay verdiği tutulmaya devam eder.
    public async Task<(KodSonucu Sonuc, OnayKodu? Kayit)> DogrulaAsync(int kullaniciId, string? girilen)
    {
        var kod = new string((girilen ?? "").Where(char.IsAsciiDigit).ToArray());
        if (kod != SorumluKodu) return (KodSonucu.Hatali, null);

        var simdi = DateTime.Now;
        var kayit = new OnayKodu { KullaniciID = kullaniciId, GonderimTarihi = simdi, SonGecerlilik = simdi, DenemeSayisi = 1, KullanimTarihi = simdi };
        kayit.KodHash = hasher.HashPassword(kayit, kod);
        db.OnayKodlari.Add(kayit);
        await db.SaveChangesAsync();
        return (KodSonucu.Basarili, kayit);
    }

    public static string HataMesaji(KodSonucu sonuc) => sonuc switch
    {
        KodSonucu.Hatali => "Sorumlu kodu hatalı.",
        KodSonucu.SuresiDoldu => "Doğrulama kodunun süresi doldu; yeni kod isteyiniz.",
        KodSonucu.DenemeHakkiBitti => "Bu kod için deneme hakkınız bitti; yeni kod isteyiniz.",
        _ => "Geçerli bir doğrulama kodu yok; önce \"E-postama doğrulama kodu gönder\" düğmesiyle kod isteyiniz."
    };

    public static (OnayKodu Kayit, string Kod) KodOlustur(int kullaniciId, DateTime simdi)
    {
        var kod = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");
        var kayit = new OnayKodu { KullaniciID = kullaniciId, GonderimTarihi = simdi, SonGecerlilik = simdi.Add(Gecerlilik) };
        kayit.KodHash = hasher.HashPassword(kayit, kod);
        return (kayit, kod);
    }

    public static KodSonucu Dogrula(OnayKodu? kayit, string? girilen, DateTime simdi)
    {
        if (kayit is null || kayit.KullanimTarihi is not null) return KodSonucu.KodYok;
        if (kayit.DenemeSayisi >= MaxDeneme) return KodSonucu.DenemeHakkiBitti;
        if (simdi > kayit.SonGecerlilik) return KodSonucu.SuresiDoldu;

        // "123 456" gibi boşluklu yazımlar da kabul edilir
        var kod = new string((girilen ?? "").Where(char.IsAsciiDigit).ToArray());
        kayit.DenemeSayisi++;
        if (kod.Length != KodUzunlugu || hasher.VerifyHashedPassword(kayit, kayit.KodHash, kod) == PasswordVerificationResult.Failed)
            return kayit.DenemeSayisi >= MaxDeneme ? KodSonucu.DenemeHakkiBitti : KodSonucu.Hatali;

        kayit.KullanimTarihi = simdi;
        return KodSonucu.Basarili;
    }

    // Yeni kod istenebilmesi için kalan saniye (0: hemen gönderilebilir)
    public static int BeklemeSaniyesi(OnayKodu? son, DateTime simdi) =>
        son is not null && simdi < son.GonderimTarihi.Add(TekrarGonderimBeklemesi)
            ? (int)Math.Ceiling((son.GonderimTarihi.Add(TekrarGonderimBeklemesi) - simdi).TotalSeconds)
            : 0;

    // Yeni kod gönderilince öncekiler geçersiz olur: her zaman en son gönderilen kodla eşleştirilir
    private Task<OnayKodu?> SonKodAsync(int kullaniciId) =>
        db.OnayKodlari.Where(x => x.KullaniciID == kullaniciId)
            .OrderByDescending(x => x.GonderimTarihi).ThenByDescending(x => x.OnayKoduID)
            .FirstOrDefaultAsync();
}
