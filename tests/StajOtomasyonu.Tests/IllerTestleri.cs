using StajOtomasyonu.Web.Infrastructure;

namespace StajOtomasyonu.Tests;

// Firma şehri 81 il listesinden seçilir; farklı yazımlar aynı ile çevrilir.
public class IllerTestleri
{
    [Fact]
    public void Listede_tekrarsiz_81_il_var()
    {
        Assert.Equal(81, Iller.Liste.Count);
        Assert.Equal(81, Iller.Liste.Distinct().Count());
    }

    [Theory]
    [InlineData("konya", "Konya")]
    [InlineData("  KONYA ", "Konya")]
    [InlineData("istanbul", "İstanbul")]
    [InlineData("İSTANBUL", "İstanbul")]
    [InlineData("ığdır", "Iğdır")]
    [InlineData("ŞANLIURFA", "Şanlıurfa")]
    [InlineData("Izmir", null)]   // Türkçe I ≠ İ: yanlış yazım listede bulunmaz
    [InlineData("Paris", null)]
    [InlineData("", null)]
    [InlineData(null, null)]
    public void Yazim_listedeki_il_adina_cevrilir(string? girilen, string? beklenen) =>
        Assert.Equal(beklenen, Iller.Bul(girilen));

    [Fact]
    public void Liste_Turk_alfabesine_gore_sirali()
    {
        var i = Iller.Liste.ToList();
        Assert.True(i.IndexOf("Çanakkale") > i.IndexOf("Bursa") && i.IndexOf("Çanakkale") < i.IndexOf("Denizli"));
        Assert.True(i.IndexOf("Kırşehir") < i.IndexOf("Kilis"));   // ı, i'den önce gelir
        Assert.True(i.IndexOf("Şırnak") > i.IndexOf("Sivas") && i.IndexOf("Şırnak") < i.IndexOf("Tekirdağ"));
    }
}
