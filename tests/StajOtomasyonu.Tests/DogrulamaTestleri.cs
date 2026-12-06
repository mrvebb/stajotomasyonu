using Microsoft.AspNetCore.Identity;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

public class OgrenciNoVeTcknTestleri
{
    // Numara: 2 hane giriş yılı + bölüm kodu (3301) + sıra; giriş yılı serbesttir
    [Theory]
    [InlineData("233301047")]
    [InlineData(" 233301001 ")]
    [InlineData("243301001")] // 2024 girişli
    [InlineData("263301120")] // 2026 girişli
    [InlineData("223301058")] // 2022 girişli
    [InlineData("123301015")] // 2012 girişli
    public void Her_giris_yilindan_bolum_numarasi_kabul_edilir(string no) => Assert.Null(Dogrulama.OgrenciNoHatasi(no, "3301"));

    [Theory]
    [InlineData("213311001")] // başka bölüm
    [InlineData("243401001")] // başka fakülte
    [InlineData("330100123")] // bölüm kodu yanlış yerde
    public void Bolum_kodu_uymayan_numara_reddedilir(string no) =>
        Assert.Contains("giriş yılından sonra 3301 gelir", Dogrulama.OgrenciNoHatasi(no, "3301"));

    [Theory]
    [InlineData("23330104")]   // 8 hane
    [InlineData("2333010470")] // 10 hane
    [InlineData("23330104a")]
    [InlineData("")]
    [InlineData(null)]
    public void Dokuz_haneli_olmayan_numara_reddedilir(string? no) =>
        Assert.Contains("9 haneli", Dogrulama.OgrenciNoHatasi(no, "3301"));

    [Fact]
    public void Bolum_kodu_ayardan_degistirilebilir()
    {
        Assert.Null(Dogrulama.OgrenciNoHatasi("243302001", "3302"));
        Assert.NotNull(Dogrulama.OgrenciNoHatasi("243301001", "3302"));
    }

    [Fact]
    public void Ornek_numara_bu_yilin_girisi_ve_bolum_koduyla_uretilir()
    {
        var ornek = Dogrulama.OrnekOgrenciNo("3301");
        Assert.Equal(9, ornek.Length);
        Assert.Equal($"{DateTime.Today.Year % 100:00}3301001", ornek);
        Assert.Null(Dogrulama.OgrenciNoHatasi(ornek, "3301"));
    }

    [Fact]
    public void Ogrenci_epostasi_numaradan_uretilir() =>
        Assert.Equal("233301047@ogr.selcuk.edu.tr", Dogrulama.OgrenciEpostasi("233301047"));

    [Fact]
    public void Tckn_algoritmasi()
    {
        var gecerli = Dogrulama.TcknTamamla("100000007");
        Assert.True(Dogrulama.TcknGecerliMi(gecerli));
        Assert.False(Dogrulama.TcknGecerliMi(gecerli[..10] + ((gecerli[10] - '0' + 1) % 10)));
        Assert.False(Dogrulama.TcknGecerliMi("01234567890")); // 0 ile başlayamaz
        Assert.False(Dogrulama.TcknGecerliMi("1234"));
    }

    [Theory]
    [InlineData("kisa1", false)]
    [InlineData("sadeceharf", false)]
    [InlineData("12345678", false)]
    [InlineData("Staj2026", true)]
    public void Sifre_kurali(string sifre, bool gecerli) => Assert.Equal(gecerli, Dogrulama.SifreHatasi(sifre) is null);
}

public class EpostaDogrulamaTestleri
{
    private readonly EpostaDogrulama dogrulama = new(new PasswordHasher<Kullanici>());
    private static readonly DateTime Simdi = new(2026, 10, 8, 10, 0, 0);

    private static Kullanici YeniKullanici() =>
        new() { KullaniciID = 1, Email = "233301047@ogr.selcuk.edu.tr", Rol = Rol.Ogrenci, Ad = "A", Soyad = "B", SifreHash = "-", EpostaDogrulandiMi = false };

    [Fact]
    public void Kod_alti_hanelidir_ve_acik_saklanmaz()
    {
        var k = YeniKullanici();
        var kod = dogrulama.KodOlustur(k, Simdi);
        Assert.Matches("^[0-9]{6}$", kod);
        Assert.NotNull(k.DogrulamaKoduHash);
        Assert.DoesNotContain(kod, k.DogrulamaKoduHash!);
    }

    [Fact]
    public void Dogru_kod_hesabi_dogrular()
    {
        var k = YeniKullanici();
        var kod = dogrulama.KodOlustur(k, Simdi);
        Assert.Equal(KodSonucu.Basarili, dogrulama.Dogrula(k, kod[..3] + " " + kod[3..], Simdi.AddMinutes(5)));
        Assert.True(k.EpostaDogrulandiMi);
        Assert.Null(k.DogrulamaKoduHash);
        // Kod tek kullanımlıktır
        Assert.Equal(KodSonucu.KodYok, dogrulama.Dogrula(k, kod, Simdi.AddMinutes(6)));
    }

    [Fact]
    public void Suresi_dolan_kod_kabul_edilmez()
    {
        var k = YeniKullanici();
        var kod = dogrulama.KodOlustur(k, Simdi);
        Assert.Equal(KodSonucu.SuresiDoldu, dogrulama.Dogrula(k, kod, Simdi + EpostaDogrulama.Gecerlilik + TimeSpan.FromSeconds(1)));
        Assert.False(k.EpostaDogrulandiMi);
    }

    [Fact]
    public void Bes_hatali_denemeden_sonra_dogru_kod_da_kabul_edilmez()
    {
        var k = YeniKullanici();
        var kod = dogrulama.KodOlustur(k, Simdi);
        var yanlis = kod == "000000" ? "111111" : "000000";
        for (var i = 1; i < EpostaDogrulama.MaxDeneme; i++)
            Assert.Equal(KodSonucu.Hatali, dogrulama.Dogrula(k, yanlis, Simdi));
        Assert.Equal(KodSonucu.DenemeHakkiBitti, dogrulama.Dogrula(k, yanlis, Simdi));
        Assert.Equal(KodSonucu.DenemeHakkiBitti, dogrulama.Dogrula(k, kod, Simdi));
        Assert.False(k.EpostaDogrulandiMi);
    }

    [Fact]
    public void Yeni_kod_eskisini_gecersiz_kilar()
    {
        var k = YeniKullanici();
        var eski = dogrulama.KodOlustur(k, Simdi);
        string yeni;
        do { yeni = dogrulama.KodOlustur(k, Simdi.AddMinutes(2)); } while (yeni == eski);
        Assert.Equal(KodSonucu.Hatali, dogrulama.Dogrula(k, eski, Simdi.AddMinutes(3)));
        Assert.Equal(KodSonucu.Basarili, dogrulama.Dogrula(k, yeni, Simdi.AddMinutes(3)));
    }

    [Fact]
    public void Tekrar_gonderim_icin_bekleme_suresi()
    {
        var k = YeniKullanici();
        Assert.Equal(0, EpostaDogrulama.BeklemeSaniyesi(k, Simdi));
        dogrulama.KodOlustur(k, Simdi);
        Assert.Equal(60, EpostaDogrulama.BeklemeSaniyesi(k, Simdi));
        Assert.Equal(15, EpostaDogrulama.BeklemeSaniyesi(k, Simdi.AddSeconds(45)));
        Assert.Equal(0, EpostaDogrulama.BeklemeSaniyesi(k, Simdi.AddSeconds(60)));
    }
}

public class MezuniyetHesaplayiciTestleri
{
    private static readonly StajAyarlari Ayar = new(20, 20, 4, 4, 3, 7, 7, 50, 10, [".pdf"]);
    private static StajKaydi S(StajAsamasi a, BasvuruDurumu d, int? kabul = null, int gun = 20, int gunOnce = 0) =>
        new(a, d, kabul, gun, new DateTime(2026, 1, 1).AddDays(-gunOnce));

    [Fact]
    public void Iki_staj_basariliysa_mezuniyete_uygundur()
    {
        var d = MezuniyetHesaplayici.Hesapla([S(StajAsamasi.Staj1, BasvuruDurumu.Basarili), S(StajAsamasi.Staj2, BasvuruDurumu.Basarili)], Ayar);
        Assert.True(d.UygunMu);
        Assert.Equal(40, d.ToplamKabulGun);
    }

    [Fact]
    public void Basarisiz_staj_gun_kazandirmaz_ve_asamayi_tamamlamaz()
    {
        // Sonuç geçti/kaldı şeklindedir: başarısız stajın komisyona kaydedilmiş günleri olsa bile sayılmaz
        var d = MezuniyetHesaplayici.Hesapla([S(StajAsamasi.Staj1, BasvuruDurumu.Basarisiz, kabul: 16), S(StajAsamasi.Staj2, BasvuruDurumu.Basarili)], Ayar);
        Assert.False(d.UygunMu);
        Assert.False(d.Staj1.Tamamlandi);
        Assert.Equal(0, d.Staj1.KabulEdilenGun);
        Assert.Equal(20, d.Staj1.EksikGun);
    }

    [Fact]
    public void Basarisiz_stajdan_sonra_tekrar_yapilan_basarili_staj_asamayi_tamamlar()
    {
        var d = MezuniyetHesaplayici.Hesapla([S(StajAsamasi.Staj1, BasvuruDurumu.Basarisiz, gunOnce: 200), S(StajAsamasi.Staj1, BasvuruDurumu.Basarili)], Ayar);
        Assert.True(d.Staj1.Tamamlandi);
        Assert.Equal(20, d.Staj1.KabulEdilenGun);
    }

    [Fact]
    public void Bir_asamanin_fazla_gunu_digerinin_eksigini_kapatmaz()
    {
        var d = MezuniyetHesaplayici.Hesapla([S(StajAsamasi.Staj1, BasvuruDurumu.Basarili, kabul: 40, gun: 40)], Ayar);
        Assert.Equal(40, d.ToplamKabulGun);
        Assert.False(d.UygunMu);
        Assert.False(d.Staj2.Tamamlandi);
    }

    [Fact]
    public void Devam_eden_ve_reddedilen_stajlar_gun_kazandirmaz()
    {
        var d = MezuniyetHesaplayici.Hesapla([S(StajAsamasi.Staj1, BasvuruDurumu.Reddedildi, gunOnce: 30), S(StajAsamasi.Staj1, BasvuruDurumu.DevamEdiyor)], Ayar);
        Assert.Equal(0, d.Staj1.KabulEdilenGun);
        Assert.Equal(BasvuruDurumu.DevamEdiyor, d.Staj1.SonDurum); // en yeni başvurunun durumu
    }
}
