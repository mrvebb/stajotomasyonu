using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

public class YazimStandardiTestleri
{
    [Theory]
    [InlineData("ahmet", "Ahmet")]
    [InlineData("AHMET YILMAZ", "Ahmet Yılmaz")]
    [InlineData("İNAN", "İnan")]
    [InlineData("ERYEŞİL", "Eryeşil")]
    [InlineData("ışık", "Işık")]
    [InlineData("iLKAY", "İlkay")]
    [InlineData("  mehmet   ali  ", "Mehmet Ali")]
    [InlineData("ayşe-nur", "Ayşe-Nur")]
    [InlineData("Zeynep", "Zeynep")]
    [InlineData("", "")]
    [InlineData(null, "")]
    public void AdDuzelt_AhmetYilmazBicimi(string? girdi, string beklenen) =>
        Assert.Equal(beklenen, Dogrulama.AdDuzelt(girdi));

    [Theory]
    [InlineData("  Konya   Yazılım A.Ş. ", "Konya Yazılım A.Ş.")]
    [InlineData("IBM Türk", "IBM Türk")] // büyük/küçük harf korunur
    public void BosluklariSadelestir_HarfleriDegistirmez(string girdi, string beklenen) =>
        Assert.Equal(beklenen, Dogrulama.BosluklariSadelestir(girdi));

    [Theory]
    [InlineData(Rol.Ogrenci, true)]
    [InlineData(Rol.Komisyon, true)]
    [InlineData(Rol.IsyeriSorumlusu, true)]
    [InlineData(Rol.Kpto, false)]
    [InlineData(Rol.BolumBaskani, false)]
    public void KisiRoluMu_BirimHesaplariHaric(Rol rol, bool beklenen) =>
        Assert.Equal(beklenen, Dogrulama.KisiRoluMu(rol));
}
