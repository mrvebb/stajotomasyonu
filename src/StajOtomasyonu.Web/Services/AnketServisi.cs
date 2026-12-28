using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// OgrenciAdi yalnızca komisyon ve bölüm başkanı için doldurulur; öğrencilere isimsiz gösterilir
public record AnketGorusu(string? OgrenciAdi, string AkademikYil, double Ortalama, string? Gorus);

public record AnketOzeti(int Sayi, double Ortalama, IReadOnlyList<double> SoruOrtalamalari, IReadOnlyList<AnketGorusu> Gorusler);

public class AnketServisi(StajDbContext db)
{
    // Soruların sırası IsyeriAnketi alanlarıyla aynıdır: Ilgi, Ogrenme, Ortam, Tavsiye
    public static readonly (string Alan, string Soru)[] Sorular =
    [
        (nameof(IsyeriAnketi.Ilgi), "İş yerinde benimle ilgilendiler, sorularıma yanıt verdiler."),
        (nameof(IsyeriAnketi.Ogrenme), "Bölümümle ilgili işler verildi, yeni şeyler öğrendim."),
        (nameof(IsyeriAnketi.Ortam), "Çalışma ortamı ve olanakları yeterliydi."),
        (nameof(IsyeriAnketi.Tavsiye), "Bu iş yerini diğer öğrencilere tavsiye ederim."),
    ];

    // Anket staj bitince doldurulur: son gün geldiğinde veya defter gönderildikten sonra
    public static bool Doldurulabilir(StajBasvurusu b, DateOnly bugun) =>
        Durumlar.DefterliDurumlar.Contains(b.Durum) && (b.Durum != BasvuruDurumu.DevamEdiyor || bugun >= b.BitisTarihi);

    // Kurumun anket özeti; hiç anket yoksa null
    public async Task<AnketOzeti?> OzetAsync(int firmaId, bool isimli)
    {
        var anketler = await db.IsyeriAnketleri.Where(a => a.Basvuru.FirmaID == firmaId)
            .OrderByDescending(a => a.Basvuru.BaslangicTarihi)
            .Select(a => new
            {
                a.Ilgi, a.Ogrenme, a.Ortam, a.Tavsiye, a.Gorus, a.Basvuru.Donem.AkademikYil,
                Ad = isimli ? a.Basvuru.Ogrenci.Kullanici.Ad + " " + a.Basvuru.Ogrenci.Kullanici.Soyad : null
            }).AsNoTracking().ToListAsync();
        if (anketler.Count == 0) return null;

        double[] sorular = [anketler.Average(a => a.Ilgi), anketler.Average(a => a.Ogrenme), anketler.Average(a => a.Ortam), anketler.Average(a => a.Tavsiye)];
        return new AnketOzeti(anketler.Count, sorular.Average(), sorular,
            anketler.Select(a => new AnketGorusu(a.Ad, a.AkademikYil, (a.Ilgi + a.Ogrenme + a.Ortam + a.Tavsiye) / 4.0, a.Gorus)).ToList());
    }

    // Listelerde gösterilen kurum puanları: FirmaID → (anket sayısı, ortalama)
    public async Task<Dictionary<int, (int Sayi, double Ortalama)>> PuanlarAsync() =>
        (await db.IsyeriAnketleri.Select(a => new { a.Basvuru.FirmaID, a.Ilgi, a.Ogrenme, a.Ortam, a.Tavsiye }).AsNoTracking().ToListAsync())
        .GroupBy(a => a.FirmaID)
        .ToDictionary(g => g.Key, g => (g.Count(), g.Average(a => (a.Ilgi + a.Ogrenme + a.Ortam + a.Tavsiye) / 4.0)));
}
