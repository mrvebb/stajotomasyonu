using System.IO.Compression;
using System.Text;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Tests;

// Aralık 2026 istekleri: iş yeri anketi, Excel'den öğrenci ekleme, sigorta uzatma, dönem beklemeyen staj, tek başvuru
public class OgrenciAktarimiTestleri
{
    private static string Tc(int i) => Dogrulama.TcknTamamla((100000100 + i).ToString());
    private static List<OgrenciSatiri> Coz(ExcelTablosu t) => OgrenciAktarimi.Coz(new MemoryStream(t.Olustur()), "3301");

    [Fact]
    public void Sablondaki_satirlar_okunur_adlar_duzeltilir_yariyil_siniftan_gelir()
    {
        var o = Coz(new ExcelTablosu("x").Aciklama("2026 listesi").BosSatir().Basliklar(OgrenciAktarimi.SablonBasliklari)
            .Ekle("243301001", "IŞIL", "ÇAĞLAR", Tc(1), 3, null, "0555 111 22 33")
            .Ekle(243301002, "ali can", "yılmaz", long.Parse(Tc(2)), "4. sınıf", 7));
        Assert.All(o, x => Assert.Empty(x.Hatalar));
        Assert.Equal(("243301001", "Işıl", "Çağlar", (byte)3, (byte)6, "0555 111 22 33"), (o[0].OgrenciNo, o[0].Ad, o[0].Soyad, o[0].Sinif, o[0].TamamlananYariyil, o[0].Telefon));
        Assert.Equal(("243301002", "Ali Can", Tc(2), (byte)4, (byte)7), (o[1].OgrenciNo, o[1].Ad, o[1].TCKN, o[1].Sinif, o[1].TamamlananYariyil));
    }

    [Fact]
    public void Farkli_basliklar_ve_tek_sutunda_ad_soyad_taninir()
    {
        var o = Assert.Single(Coz(new ExcelTablosu("x").Basliklar("SINIFI", "T.C. KIMLIK NO", "ADI SOYADI", "ÖĞRENCİ NUMARASI")
            .Ekle(2, Tc(1), "Ayşe Nur Demir", "243301001")));
        Assert.Empty(o.Hatalar);
        Assert.Equal(("Ayşe Nur", "Demir", (byte)4), (o.Ad, o.Soyad, o.TamamlananYariyil));
    }

    [Fact]
    public void Hatali_ve_tekrarli_satirlar_isaretlenir()
    {
        var o = Coz(new ExcelTablosu("x").Basliklar(OgrenciAktarimi.SablonBasliklari)
            .Ekle("243301001", "Ali", "Can", Tc(1), 3)
            .Ekle("243301001", "Veli", "Can", Tc(2), 3)     // numara tekrar
            .Ekle("249901001", "Veli", "Can", Tc(3), 3)     // bölüm kodu yanlış
            .Ekle("243301004", "Veli", "Can", "12345678901", 3)
            .Ekle("243301005", "Veli", "", Tc(5), 12));
        Assert.Equal([0, 1, 1, 1, 2], o.Select(x => x.Hatalar.Count));
    }

    [Fact]
    public void Eksik_sutun_ve_gecersiz_dosya_anlasilir_hata_verir()
    {
        Assert.Contains("T.C. Kimlik No", Assert.Throws<InvalidDataException>(() => Coz(new ExcelTablosu("x").Basliklar("Öğrenci No", "Ad", "Soyad", "Sınıf"))).Message);
        Assert.Throws<InvalidDataException>(() => Coz(new ExcelTablosu("x").Ekle("boş")));
        Assert.Throws<InvalidDataException>(() => OgrenciAktarimi.Coz(new MemoryStream(Encoding.UTF8.GetBytes("PK bozuk dosya")), "3301"));
    }

    // Gerçek Excel metinleri ayrı bir tabloda (sharedStrings), uzun sayıları üslü biçimde saklar
    [Fact]
    public void Excel_ortak_metin_tablosu_ve_uslu_sayilar_okunur()
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, true))
        {
            void Yaz(string ad, string xml) { using var w = new StreamWriter(zip.CreateEntry(ad).Open()); w.Write(xml); }
            const string ns = "xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"";
            Yaz("xl/sharedStrings.xml", $"<sst {ns}><si><t>Ad</t></si><si><r><t>Öğrenci </t></r><r><t>No</t></r></si></sst>");
            Yaz("xl/worksheets/sheet1.xml", $"<worksheet {ns}><sheetData><row r=\"1\"><c r=\"A1\" t=\"s\"><v>0</v></c><c r=\"C1\" t=\"s\"><v>1</v></c></row>"
                + "<row r=\"3\"><c r=\"C3\"><v>2.43301001E8</v></c></row></sheetData></worksheet>");
        }
        ms.Position = 0;
        var s = ExcelOkuyucu.Oku(ms, 10);
        Assert.Equal(["Ad", "", "Öğrenci No"], s[0].Hucreler);
        Assert.Equal((3, "243301001"), (s[1].No, s[1].Hucreler[2]));
    }
}

public class SigortaUzatmaTestleri
{
    private static StajBasvurusu Staj(BasvuruDurumu durum = BasvuruDurumu.DevamEdiyor) => new()
    {
        Durum = durum, Firma = new Firma { FirmaAdi = "F", Adres = "-", Sehir = "Konya" }, Departman = "-",
        BaslangicTarihi = new(2026, 10, 12), BitisTarihi = new(2026, 11, 6), ToplamIsGunu = 20, SgkGirisTarihi = new(2026, 10, 12)
    };

    [Fact]
    public void Eklenen_gun_yalnizca_sigorta_bitisini_degistirir()
    {
        var b = Staj();
        b.SgkEkGun = 5;
        Assert.Equal(new DateOnly(2026, 11, 11), SgkKurallari.OnerilenCikisTarihi(b));
        Assert.False(SgkKurallari.CikisYapilabilirMi(b, new(2026, 11, 10)));
        Assert.True(SgkKurallari.CikisYapilabilirMi(b, new(2026, 11, 11)));
        Assert.Equal((new DateOnly(2026, 11, 6), 20), (b.BitisTarihi, b.DefterGunSayisi));

        b.BitisTarihi = new(2026, 11, 9); // komisyon onaylı izin: sigorta da birlikte uzar
        Assert.Equal(new DateOnly(2026, 11, 14), SgkKurallari.SigortaBitisi(b));
    }

    [Fact]
    public void Uzatma_kurallari()
    {
        Assert.Null(SgkKurallari.UzatmaHatasi(Staj(), 5, "Resmî yazı"));
        Assert.Null(SgkKurallari.UzatmaHatasi(Staj(), 0, null));
        Assert.NotNull(SgkKurallari.UzatmaHatasi(Staj(), 5, " "));
        Assert.NotNull(SgkKurallari.UzatmaHatasi(Staj(), -1, "x"));
        Assert.NotNull(SgkKurallari.UzatmaHatasi(Staj(), 61, "x"));
        Assert.NotNull(SgkKurallari.UzatmaHatasi(Staj(BasvuruDurumu.IptalEdildi), 5, "x"));
        var cikmis = Staj(BasvuruDurumu.Basarili);
        cikmis.SgkCikisTarihi = cikmis.BitisTarihi;
        Assert.NotNull(SgkKurallari.UzatmaHatasi(cikmis, 5, "x"));
    }
}

public class DonemsizStajVeTekBasvuruTestleri
{
    private static StajDbContext Db() => new(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    [Theory]
    [InlineData(2027, 1, 15, "2026-2027", DonemTipi.Guz)]
    [InlineData(2027, 3, 1, "2026-2027", DonemTipi.Bahar)]
    [InlineData(2027, 8, 31, "2026-2027", DonemTipi.Yaz)]
    [InlineData(2027, 9, 1, "2027-2028", DonemTipi.Guz)]
    public async Task Tanimli_donem_yoksa_basvuruya_kapali_donem_olusur(int y, int a, int g, string yil, DonemTipi tip)
    {
        using var db = Db();
        var tarih = new DateOnly(y, a, g);
        var d = await new BasvuruKurallari(db).SerbestDonemAsync(tarih);
        await db.SaveChangesAsync();
        Assert.Equal((yil, tip, false), (d.AkademikYil, d.DonemTipi, d.AktifMi));
        Assert.True(d.BaslangicTarihi <= tarih && tarih <= d.BitisTarihi);
        Assert.Same(d, await new BasvuruKurallari(db).SerbestDonemAsync(tarih)); // ikinci başvuruda yeniden oluşmaz
    }

    [Fact]
    public async Task Tarihi_kapsayan_donem_kapali_olsa_da_kullanilir()
    {
        using var db = Db();
        var guz = new AkademikDonem { AkademikYil = "2026-2027", DonemTipi = DonemTipi.Guz, BaslangicTarihi = new(2026, 9, 21), BitisTarihi = new(2027, 2, 26), AktifMi = false };
        db.Add(guz);
        await db.SaveChangesAsync();
        Assert.Same(guz, await new BasvuruKurallari(db).SerbestDonemAsync(new(2027, 2, 10)));
    }

    [Fact]
    public void Devam_zorunlu_dersi_olmayandan_yaz_stajinda_da_transkript_istenir() =>
        Assert.Contains(EvrakKodlari.Transkript, BasvuruKurallari.GonderimEvraklari(new StajBasvurusu { DevamZorunluDersYok = true, StajDonemiTipi = StajDonemiTipi.YazTatili }));

    [Fact]
    public void Aktif_basvurusu_olan_ogrenci_yeni_basvuruya_yonlendirilmez()
    {
        static StajBasvurusu B(StajAsamasi a, BasvuruDurumu d) => new() { StajAsamasi = a, Durum = d };
        Assert.Null(BasvuruKurallari.YeniBasvuruyuEngelleyen([]));
        Assert.NotNull(BasvuruKurallari.YeniBasvuruyuEngelleyen([B(StajAsamasi.Staj1, BasvuruDurumu.Gonderildi)]));
        Assert.Null(BasvuruKurallari.YeniBasvuruyuEngelleyen([B(StajAsamasi.Staj1, BasvuruDurumu.KomisyonOnayladi)]));
        var staj2 = B(StajAsamasi.Staj2, BasvuruDurumu.Gonderildi);
        Assert.Same(staj2, BasvuruKurallari.YeniBasvuruyuEngelleyen([B(StajAsamasi.Staj1, BasvuruDurumu.Basarili), staj2]));
        Assert.Contains("reddedilirse", BasvuruKurallari.AyniAsamaMesaji(staj2));
    }

    [Fact]
    public void En_gec_baslangic_gereken_is_gununu_sigdirir()
    {
        var bitis = new DateOnly(2027, 9, 17);
        HashSet<DateOnly> tatiller = [new(2027, 8, 30)];
        var son = IsGunuHesaplayici.SonBaslangicHesapla(bitis, 20, false, tatiller);
        Assert.Equal(20, IsGunuHesaplayici.IsGunuSay(son, bitis, false, tatiller));
        Assert.True(IsGunuHesaplayici.IsGunuSay(son.AddDays(1), bitis, false, tatiller) < 20);
    }
}

public class AnketTestleri
{
    [Fact]
    public void Anket_staj_bitmeden_doldurulamaz()
    {
        var b = new StajBasvurusu { Durum = BasvuruDurumu.DevamEdiyor, BitisTarihi = new(2026, 11, 6) };
        Assert.False(AnketServisi.Doldurulabilir(b, new(2026, 11, 5)));
        Assert.True(AnketServisi.Doldurulabilir(b, new(2026, 11, 6)));
        b.Durum = BasvuruDurumu.IptalEdildi;
        Assert.False(AnketServisi.Doldurulabilir(b, new(2027, 1, 1)));
        b.Durum = BasvuruDurumu.Basarili;
        Assert.True(AnketServisi.Doldurulabilir(b, new(2027, 1, 1)));
    }

    [Fact]
    public async Task Ogrenciler_isimsiz_komisyon_isimli_gorur()
    {
        using var db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var b = new StajBasvurusu
        {
            Ogrenci = new Ogrenci { OgrenciNo = "233301001", TCKN = "10000000146", Kullanici = new Kullanici { Email = "o@x", SifreHash = "-", Rol = Rol.Ogrenci, Ad = "Ali", Soyad = "Can" } },
            Firma = new Firma { FirmaAdi = "F", Adres = "-", Sehir = "Konya" }, Donem = new AkademikDonem { AkademikYil = "2026-2027" }, Departman = "-",
            Durum = BasvuruDurumu.Basarili, IsyeriAnketi = new IsyeriAnketi { Ilgi = 5, Ogrenme = 4, Ortam = 3, Tavsiye = 4, Gorus = "İyi" }
        };
        db.Add(b);
        await db.SaveChangesAsync();
        var servis = new AnketServisi(db);

        var acik = (await servis.OzetAsync(b.FirmaID, isimli: false))!;
        Assert.Equal((1, 4.0), (acik.Sayi, acik.Ortalama));
        Assert.Equal([5, 4, 3, 4], acik.SoruOrtalamalari);
        Assert.Null(acik.Gorusler[0].OgrenciAdi);
        Assert.Equal("Ali Can", (await servis.OzetAsync(b.FirmaID, isimli: true))!.Gorusler[0].OgrenciAdi);
        Assert.Null(await servis.OzetAsync(b.FirmaID + 1, isimli: true));
        Assert.Equal((1, 4.0), (await servis.PuanlarAsync())[b.FirmaID]);
    }
}
