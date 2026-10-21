using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

public class GirisKilidiTestleri
{
    private static readonly DateTime Simdi = new(2026, 10, 21, 10, 0, 0);
    private const string Email = "233301047@ogr.selcuk.edu.tr";

    private static GirisKilidi Hatali(int adet, TimeSpan? aralik = null)
    {
        var kilit = new GirisKilidi();
        for (var i = 0; i < adet; i++)
            kilit.HataliDeneme(Email, Simdi.Add((aralik ?? TimeSpan.Zero) * i));
        return kilit;
    }

    [Fact]
    public void Besinci_hatali_denemede_hesap_kilitlenir()
    {
        var kilit = Hatali(GirisKilidi.MaxHataliDeneme - 1);
        Assert.Null(kilit.KalanKilit(Email, Simdi));
        Assert.Equal(1, kilit.KalanHak(Email, Simdi));

        Assert.True(kilit.HataliDeneme(Email, Simdi));
        Assert.NotNull(kilit.KalanKilit(Email, Simdi.AddMinutes(1)));
    }

    [Fact]
    public void Kilit_suresi_dolunca_giris_yeniden_acilir()
    {
        var kilit = Hatali(GirisKilidi.MaxHataliDeneme);
        Assert.Null(kilit.KalanKilit(Email, Simdi.Add(GirisKilidi.KilitSuresi).AddSeconds(1)));
    }

    [Fact]
    public void Eski_hatalar_sayilmaz()
    {
        // Hatalar sayım süresinden daha seyrek yapılırsa kilit oluşmaz
        var kilit = Hatali(GirisKilidi.MaxHataliDeneme, GirisKilidi.SayimSuresi.Add(TimeSpan.FromMinutes(1)));
        Assert.Null(kilit.KalanKilit(Email, Simdi.Add(GirisKilidi.SayimSuresi * GirisKilidi.MaxHataliDeneme)));
    }

    [Fact]
    public void Basarili_giris_sayaci_temizler_ve_buyuk_kucuk_harf_fark_etmez()
    {
        var kilit = Hatali(GirisKilidi.MaxHataliDeneme - 1);
        kilit.Temizle(Email.ToUpperInvariant());
        Assert.Equal(GirisKilidi.MaxHataliDeneme, kilit.KalanHak(Email, Simdi));
    }
}
