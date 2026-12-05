using System.Globalization;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;

namespace StajOtomasyonu.Web.Infrastructure;

// Türkiye'nin 81 ili. Yurt içi firmaların şehri bu listeden seçilir (elle yazılmaz); böylece
// "konya" / "KONYA" gibi farklı yazımlar oluşmaz ve şehre göre filtreleme tutarlı çalışır.
// Yurt dışındaki firmalarda şehir serbest yazılır.
public static class Iller
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    public static readonly IReadOnlyList<string> Liste = new[]
    {
        "Adana", "Adıyaman", "Afyonkarahisar", "Ağrı", "Aksaray", "Amasya", "Ankara", "Antalya", "Ardahan", "Artvin",
        "Aydın", "Balıkesir", "Bartın", "Batman", "Bayburt", "Bilecik", "Bingöl", "Bitlis", "Bolu", "Burdur",
        "Bursa", "Çanakkale", "Çankırı", "Çorum", "Denizli", "Diyarbakır", "Düzce", "Edirne", "Elazığ", "Erzincan",
        "Erzurum", "Eskişehir", "Gaziantep", "Giresun", "Gümüşhane", "Hakkari", "Hatay", "Iğdır", "Isparta", "İstanbul",
        "İzmir", "Kahramanmaraş", "Karabük", "Karaman", "Kars", "Kastamonu", "Kayseri", "Kırıkkale", "Kırklareli", "Kırşehir",
        "Kilis", "Kocaeli", "Konya", "Kütahya", "Malatya", "Manisa", "Mardin", "Mersin", "Muğla", "Muş",
        "Nevşehir", "Niğde", "Ordu", "Osmaniye", "Rize", "Sakarya", "Samsun", "Siirt", "Sinop", "Sivas",
        "Şanlıurfa", "Şırnak", "Tekirdağ", "Tokat", "Trabzon", "Tunceli", "Uşak", "Van", "Yalova", "Yozgat",
        "Zonguldak",
    }.Order(StringComparer.Create(Tr, ignoreCase: false)).ToList();

    private static readonly Dictionary<string, string> Anahtarlar = Liste.ToDictionary(Anahtar);

    private static string Anahtar(string ad) => ad.Trim().ToLower(Tr);

    // Yazılan ili listedeki doğru yazımına çevirir ("konya", "KONYA " → "Konya"); listede yoksa null
    // Şehir filtreleri: 81 il her zaman listelenir; kayıtlarda il dışı bir şehir (yurt dışı) varsa sona eklenir
    public static List<string> FiltreListesi(IEnumerable<string> kayitliSehirler) =>
        Liste.Concat(kayitliSehirler.Where(s => !string.IsNullOrWhiteSpace(s) && Bul(s) is null).Distinct().Order(StringComparer.Create(Tr, false))).ToList();

    public static string? Bul(string? ad) =>
        string.IsNullOrWhiteSpace(ad) ? null : Anahtarlar.GetValueOrDefault(Anahtar(ad));

    // Liste gelmeden önce elle yazılmış yurt içi firma şehirlerini doğru yazıma çevirir (her açılışta, değişiklik varsa)
    public static async Task FirmaSehirleriniDuzeltAsync(StajDbContext db)
    {
        var firmalar = await db.Firmalar.Where(f => !f.YurtDisiMi).ToListAsync();
        foreach (var f in firmalar)
            if (Bul(f.Sehir) is string dogru && dogru != f.Sehir)
                f.Sehir = dogru;
        await db.SaveChangesAsync();
    }
}

// Firma formlarındaki şehir alanı (_SehirAlani): yurt içinde 81 il listesi, yurt dışında serbest metin
public record SehirAlaniModel(string? Sehir, bool YurtDisiMi);
