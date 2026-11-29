using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// İşyeri sorumlusunun e-postasına gönderilen onay (e-imza) doğrulama kodu
public class OnayKoduTestleri
{
    private static readonly DateTime Simdi = new(2026, 11, 7, 10, 0, 0);

    [Fact]
    public void Kod_alti_hanelidir_ve_veritabanina_acik_yazilmaz()
    {
        var (kayit, kod) = OnayKoduServisi.KodOlustur(1, Simdi);
        Assert.Matches("^[0-9]{6}$", kod);
        Assert.DoesNotContain(kod, kayit.KodHash);
        Assert.Equal(Simdi + OnayKoduServisi.Gecerlilik, kayit.SonGecerlilik);
    }

    [Fact]
    public void Dogru_kod_eslesir_ve_tek_kullanimliktir()
    {
        var (kayit, kod) = OnayKoduServisi.KodOlustur(1, Simdi);
        Assert.Equal(KodSonucu.Basarili, OnayKoduServisi.Dogrula(kayit, kod[..3] + " " + kod[3..], Simdi.AddMinutes(2)));
        Assert.Equal(Simdi.AddMinutes(2), kayit.KullanimTarihi);
        Assert.Equal(KodSonucu.KodYok, OnayKoduServisi.Dogrula(kayit, kod, Simdi.AddMinutes(3)));
    }

    [Fact]
    public void Kod_istenmeden_onay_verilemez() =>
        Assert.Equal(KodSonucu.KodYok, OnayKoduServisi.Dogrula(null, "123456", Simdi));

    [Fact]
    public void Suresi_dolan_kod_kabul_edilmez()
    {
        var (kayit, kod) = OnayKoduServisi.KodOlustur(1, Simdi);
        Assert.Equal(KodSonucu.SuresiDoldu, OnayKoduServisi.Dogrula(kayit, kod, Simdi + OnayKoduServisi.Gecerlilik + TimeSpan.FromSeconds(1)));
        Assert.Null(kayit.KullanimTarihi);
    }

    [Fact]
    public void Bes_hatali_denemeden_sonra_dogru_kod_da_kabul_edilmez()
    {
        var (kayit, kod) = OnayKoduServisi.KodOlustur(1, Simdi);
        var yanlis = kod == "000000" ? "111111" : "000000";
        for (var i = 1; i < OnayKoduServisi.MaxDeneme; i++)
            Assert.Equal(KodSonucu.Hatali, OnayKoduServisi.Dogrula(kayit, yanlis, Simdi));
        Assert.Equal(KodSonucu.DenemeHakkiBitti, OnayKoduServisi.Dogrula(kayit, yanlis, Simdi));
        Assert.Equal(KodSonucu.DenemeHakkiBitti, OnayKoduServisi.Dogrula(kayit, kod, Simdi));
    }

    [Fact]
    public void Tekrar_gonderim_icin_bekleme_suresi()
    {
        Assert.Equal(0, OnayKoduServisi.BeklemeSaniyesi(null, Simdi));
        var (kayit, _) = OnayKoduServisi.KodOlustur(1, Simdi);
        Assert.Equal(60, OnayKoduServisi.BeklemeSaniyesi(kayit, Simdi));
        Assert.Equal(15, OnayKoduServisi.BeklemeSaniyesi(kayit, Simdi.AddSeconds(45)));
        Assert.Equal(0, OnayKoduServisi.BeklemeSaniyesi(kayit, Simdi.AddSeconds(60)));
    }

    [Fact]
    public async Task Sorumlu_onayi_sabit_sorumlu_koduyla_verilir()
    {
        using var db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var k = new Kullanici { Email = "muhendis@firma.example", SifreHash = "-", Rol = Rol.IsyeriSorumlusu, Ad = "A", Soyad = "B" };
        db.Kullanicilar.Add(k);
        await db.SaveChangesAsync();

        var config = new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(); // ayar yok: varsayılan 1234
        var servis = new OnayKoduServisi(db, null!, config, null!);

        var (sonuc, kayit) = await servis.DogrulaAsync(k.KullaniciID, "1111");
        Assert.Equal(KodSonucu.Hatali, sonuc);
        Assert.Null(kayit);

        // Kod her onayda tekrar kullanılabilir; her onay ayrı bir kayıt oluşturur
        for (var i = 0; i < 2; i++)
        {
            (sonuc, kayit) = await servis.DogrulaAsync(k.KullaniciID, " 1234 ");
            Assert.Equal(KodSonucu.Basarili, sonuc);
            Assert.NotNull(kayit!.KullanimTarihi);
        }
        Assert.Equal(2, await db.OnayKodlari.CountAsync());
    }
}
