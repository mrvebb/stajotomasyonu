using System.Collections.Concurrent;

namespace StajOtomasyonu.Web.Services;

// Kaba kuvvet (şifre deneme) saldırılarına karşı: aynı hesaba kısa sürede çok sayıda hatalı
// şifre girilirse hesap bir süre girişe kapatılır. Yalnızca hatalı denemeler sayılır;
// başarılı giriş veya şifre sıfırlama sayacı temizler. Bellekte tutulur (uygulama yeniden başlayınca sıfırlanır).
public class GirisKilidi
{
    public const int MaxHataliDeneme = 5;
    public static readonly TimeSpan SayimSuresi = TimeSpan.FromMinutes(15);
    public static readonly TimeSpan KilitSuresi = TimeSpan.FromMinutes(15);

    private sealed record Kayit(int HataSayisi, DateTime IlkHata, DateTime? KilitBitis);

    private readonly ConcurrentDictionary<string, Kayit> kayitlar = new();

    private static string Anahtar(string email) => email.Trim().ToLowerInvariant();

    // Hesap kilitliyse kilidin açılmasına kalan süre, değilse null
    public TimeSpan? KalanKilit(string email, DateTime simdi) =>
        kayitlar.TryGetValue(Anahtar(email), out var k) && k.KilitBitis is DateTime bitis && simdi < bitis
            ? bitis - simdi
            : null;

    // Hatalı denemeyi kaydeder; bu denemeyle hesap kilitlendiyse true döner
    public bool HataliDeneme(string email, DateTime simdi)
    {
        var yeni = kayitlar.AddOrUpdate(Anahtar(email),
            _ => new Kayit(1, simdi, null),
            (_, k) => k.KilitBitis is not null || simdi - k.IlkHata > SayimSuresi
                ? new Kayit(1, simdi, null)
                : k with { HataSayisi = k.HataSayisi + 1 });

        if (yeni.HataSayisi < MaxHataliDeneme)
            return false;

        kayitlar[Anahtar(email)] = yeni with { KilitBitis = simdi.Add(KilitSuresi) };
        return true;
    }

    // Kilit bitmeden kalan hatalı deneme hakkı
    public int KalanHak(string email, DateTime simdi) =>
        kayitlar.TryGetValue(Anahtar(email), out var k) && k.KilitBitis is null && simdi - k.IlkHata <= SayimSuresi
            ? MaxHataliDeneme - k.HataSayisi
            : MaxHataliDeneme;

    public void Temizle(string email) => kayitlar.TryRemove(Anahtar(email), out _);
}
