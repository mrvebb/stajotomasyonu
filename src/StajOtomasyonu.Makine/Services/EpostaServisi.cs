using System.Net;
using System.Net.Mail;

namespace StajOtomasyonu.Web.Services;

// appsettings.json "Eposta" bölümü. Docker'da .env dosyasındaki SMTP_* değerleriyle doldurulur.
public class EpostaAyarlari
{
    public string? SmtpSunucu { get; set; }
    public int Port { get; set; } = 587;
    public bool SslKullan { get; set; } = true;
    public string? KullaniciAdi { get; set; }
    public string? Sifre { get; set; }
    public string GonderenAdres { get; set; } = "staj@selcuk.edu.tr";
    public string GonderenAd { get; set; } = "Selçuk Üniversitesi Staj Otomasyonu";

    public bool SmtpTanimliMi => !string.IsNullOrWhiteSpace(SmtpSunucu);
}

// SMTP sunucusu tanımlıysa e-postayı gönderir. Tanımlı değilse (geliştirme / sunum bilgisayarı)
// e-postayı App_Data/postakutusu klasörüne .eml dosyası olarak yazar; dosya Outlook ile açılabilir.
public class EpostaServisi(EpostaAyarlari ayar, IWebHostEnvironment env, ILogger<EpostaServisi> log)
{
    public bool SmtpTanimliMi => ayar.SmtpTanimliMi;

    public async Task GonderAsync(string alici, string konu, string metin, string? html = null)
    {
        using var mesaj = new MailMessage
        {
            From = new MailAddress(ayar.GonderenAdres, ayar.GonderenAd),
            Subject = konu,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8,
        };
        mesaj.To.Add(alici);
        if (html is null)
            mesaj.Body = metin;
        else
        {
            // Düz metin ve HTML ayrı bölümler olarak eklenir; aksi halde HTML bölümü text/plain işaretlenir
            // ve e-posta programında ham HTML kodu görünür. Programlar son (HTML) bölümü tercih eder.
            mesaj.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(metin, System.Text.Encoding.UTF8, "text/plain"));
            mesaj.AlternateViews.Add(AlternateView.CreateAlternateViewFromString(html, System.Text.Encoding.UTF8, "text/html"));
        }

        using var smtp = new SmtpClient();
        if (ayar.SmtpTanimliMi)
        {
            smtp.Host = ayar.SmtpSunucu!;
            smtp.Port = ayar.Port;
            smtp.EnableSsl = ayar.SslKullan;
            if (!string.IsNullOrEmpty(ayar.KullaniciAdi))
                smtp.Credentials = new NetworkCredential(ayar.KullaniciAdi, ayar.Sifre);
        }
        else
        {
            var klasor = Path.Combine(env.ContentRootPath, "App_Data", "postakutusu");
            Directory.CreateDirectory(klasor);
            smtp.DeliveryMethod = SmtpDeliveryMethod.SpecifiedPickupDirectory;
            smtp.PickupDirectoryLocation = klasor;
        }

        await smtp.SendMailAsync(mesaj);
        log.LogInformation("E-posta {Yontem}: {Alici} - {Konu}", ayar.SmtpTanimliMi ? "gönderildi" : "postakutusu klasörüne yazıldı", alici, konu);
    }
}
