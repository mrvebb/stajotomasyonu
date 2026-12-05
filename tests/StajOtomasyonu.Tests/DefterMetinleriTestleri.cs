using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Tests;

// Demo staj defteri metinleri: her staj 20 gün, her gün 2-3 paragraf, konular birbirinden farklı
public class DefterMetinleriTestleri
{
    public static TheoryData<string, StajAsamasi> Stajlar => new()
    {
        { "233301047", StajAsamasi.Staj1 }, { "233301012", StajAsamasi.Staj1 },
        { "223301058", StajAsamasi.Staj1 }, { "223301058", StajAsamasi.Staj2 },
        { "123301015", StajAsamasi.Staj1 }, { "123301015", StajAsamasi.Staj2 }
    };

    [Theory, MemberData(nameof(Stajlar))]
    public void Her_staj_20_gun_ve_her_gun_2_3_paragraftir(string no, StajAsamasi asama)
    {
        var metinler = DefterMetinleri.Bul(no, asama);
        Assert.NotNull(metinler);
        Assert.Equal(20, metinler.Length);
        Assert.Equal(20, metinler.Select(m => m.Konu).Distinct().Count());
        foreach (var (konu, metin) in metinler)
        {
            Assert.False(string.IsNullOrWhiteSpace(konu));
            var paragraflar = metin.Split("\n\n");
            Assert.InRange(paragraflar.Length, 2, 3);
            Assert.All(paragraflar, p => Assert.True(p.Length >= 150, $"Kısa paragraf: {konu}"));
        }
    }

    [Fact]
    public void Bilinmeyen_staj_icin_metin_yoktur()
    {
        Assert.Null(DefterMetinleri.Bul("233301012", StajAsamasi.Staj2));
        Assert.True(DefterMetinleri.DemoSayfasiMi("rapor-sayfasi-3.pdf"));
        Assert.False(DefterMetinleri.DemoSayfasiMi("staj_raporu_sayfası.pdf"));
    }
}
