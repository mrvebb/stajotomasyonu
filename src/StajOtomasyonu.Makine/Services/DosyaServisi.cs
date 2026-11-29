namespace StajOtomasyonu.Web.Services;

public record KayitliDosya(string DosyaAdi, string DosyaYolu, long Boyut, string IcerikTipi);

// Yüklenen dosyaları wwwroot DIŞINDA saklar; dosyalara yalnızca yetki kontrolü
// yapan DosyaController üzerinden erişilebilir.
public class DosyaServisi(IConfiguration config, IWebHostEnvironment env)
{
    private static readonly Dictionary<string, string> IcerikTipleri = new()
    {
        [".pdf"] = "application/pdf",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        // Yalnızca komisyonun yüklediği indirilebilir belgeler (form şablonları) için
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xls"] = "application/vnd.ms-excel",
        [".doc"] = "application/msword",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
    };

    // Komisyonun "Dosyalar" bölümüne yükleyebileceği türler
    public static readonly string[] BelgeUzantilari = [".pdf", ".docx", ".doc", ".xlsx", ".xls"];

    public static string IcerikTipi(string dosyaAdi) =>
        IcerikTipleri.GetValueOrDefault(Path.GetExtension(dosyaAdi).ToLowerInvariant(), "application/octet-stream");

    public string KokKlasor =>
        config["YuklemeKlasoru"] is { Length: > 0 } k ? k : Path.Combine(env.ContentRootPath, "App_Data", "yuklemeler");

    // Dosyayı kaydetmeden boyut, tür ve içerik kontrolü yapar; sorun yoksa null döner
    public async Task<string?> DogrulaAsync(IFormFile? dosya, StajAyarlari ayar, string[]? izinliUzantilar = null)
    {
        if (dosya is null || dosya.Length == 0)
            return "Lütfen bir dosya seçiniz.";

        if (dosya.Length > ayar.MaxDosyaMB * 1024L * 1024L)
            return $"Dosya en fazla {ayar.MaxDosyaMB} MB olabilir.";

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var izinli = izinliUzantilar ?? ayar.Uzantilar;
        if (!izinli.Contains(uzanti) || !IcerikTipleri.ContainsKey(uzanti))
            return $"Yalnızca şu dosya türleri yüklenebilir: {string.Join(", ", izinli)}";

        // Uzantısı değiştirilmiş dosyaları engellemek için dosyanın ilk baytları kontrol edilir
        await using var akis = dosya.OpenReadStream();
        var bas = new byte[8];
        var okunan = await akis.ReadAsync(bas);
        return ImzaUyuyorMu(uzanti, bas.AsSpan(0, okunan))
            ? null
            : "Dosyanın içeriği uzantısıyla uyuşmuyor. Lütfen geçerli bir dosya yükleyiniz.";
    }

    public async Task<(string? Hata, KayitliDosya? Dosya)> KaydetAsync(IFormFile? dosya, string altKlasor, StajAyarlari ayar, string[]? izinliUzantilar = null)
    {
        if (await DogrulaAsync(dosya, ayar, izinliUzantilar) is string hata)
            return (hata, null);

        var uzanti = Path.GetExtension(dosya!.FileName).ToLowerInvariant();
        var goreliYol = Path.Combine(altKlasor, $"{Guid.NewGuid():N}{uzanti}").Replace('\\', '/');
        var tamYol = TamYol(goreliYol);
        Directory.CreateDirectory(Path.GetDirectoryName(tamYol)!);
        await using (var hedef = File.Create(tamYol))
            await dosya.CopyToAsync(hedef);

        var ad = Path.GetFileName(dosya.FileName);
        if (ad.Length > 200) ad = ad[..190] + uzanti;
        return (null, new KayitliDosya(ad, goreliYol, dosya.Length, IcerikTipleri[uzanti]));
    }

    // Demo verisi için hazır içerik kaydetme
    public async Task<KayitliDosya> KaydetAsync(byte[] icerik, string altKlasor, string dosyaAdi)
    {
        var uzanti = Path.GetExtension(dosyaAdi).ToLowerInvariant();
        var goreliYol = Path.Combine(altKlasor, $"{Guid.NewGuid():N}{uzanti}").Replace('\\', '/');
        var tamYol = TamYol(goreliYol);
        Directory.CreateDirectory(Path.GetDirectoryName(tamYol)!);
        await File.WriteAllBytesAsync(tamYol, icerik);
        return new KayitliDosya(dosyaAdi, goreliYol, icerik.Length, IcerikTipleri[uzanti]);
    }

    public string TamYol(string goreliYol)
    {
        var kok = Path.GetFullPath(KokKlasor);
        var yol = Path.GetFullPath(Path.Combine(kok, goreliYol));
        // "../" ile kök klasör dışına çıkılmasını engeller
        if (!yol.StartsWith(kok, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Geçersiz dosya yolu.");
        return yol;
    }

    public bool VarMi(string goreliYol) => File.Exists(TamYol(goreliYol));

    public void Sil(string goreliYol)
    {
        var yol = TamYol(goreliYol);
        if (File.Exists(yol)) File.Delete(yol);
    }

    private static bool ImzaUyuyorMu(string uzanti, ReadOnlySpan<byte> b) => uzanti switch
    {
        ".pdf" => b.Length >= 4 && b[0] == 0x25 && b[1] == 0x50 && b[2] == 0x44 && b[3] == 0x46,              // %PDF
        ".png" => b.Length >= 4 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47,              // .PNG
        ".jpg" or ".jpeg" => b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF,                  // JPEG
        ".docx" or ".xlsx" => b.Length >= 4 && b[0] == 0x50 && b[1] == 0x4B && b[2] == 0x03 && b[3] == 0x04, // ZIP (Office Open XML)
        ".doc" or ".xls" => b.Length >= 4 && b[0] == 0xD0 && b[1] == 0xCF && b[2] == 0x11 && b[3] == 0xE0,              // eski Office
        _ => false
    };
}
