using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Tests;

// İşlem geçmişi: işlem adları ve denetim sayfasındaki filtreler
public class IslemGecmisiTestleri : IDisposable
{
    private readonly StajDbContext db;

    public IslemGecmisiTestleri()
    {
        db = new StajDbContext(new DbContextOptionsBuilder<StajDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.IslemKayitlari.AddRange(
            Kayit(new(2026, 12, 1, 9, 0, 0), "Merve Biçer", "233301047@ogr.selcuk.edu.tr", Rol.Ogrenci, "176.88.1.2", "Başvuru komisyona gönderildi", 5),
            Kayit(new(2026, 12, 2, 10, 0, 0), "Burak Öztürk", "muhendis@konyayazilim.example", Rol.IsyeriSorumlusu, "85.105.3.4", "Defter günü onaylandı (e-imza): Geldi", 5),
            Kayit(new(2026, 12, 3, 11, 0, 0), "Onur İnan", "onur.inan@selcuk.edu.tr", Rol.Komisyon, "193.140.40.5", "Başvuru kararı verildi: Onaylandı", 6),
            Kayit(new(2026, 12, 4, 3, 41, 0), "Ziyaretçi", "admin@selcuk.edu.tr", null, "203.0.113.57", "Hatalı giriş denemesi (kayıtlı olmayan e-posta)", null, basarili: false));
        db.SaveChanges();
    }

    public void Dispose() => db.Dispose();

    private static IslemKaydi Kayit(DateTime t, string ad, string eposta, Rol? rol, string ip, string islem, int? basvuru, bool basarili = true) => new()
    {
        Tarih = t, AdSoyad = ad, Eposta = eposta, Rol = rol, IpAdresi = ip, Islem = islem, BasvuruID = basvuru, Basarili = basarili,
        Hedef = basvuru is null ? null : "Merve Biçer (233301047) · Staj 1 · 2025-2026"
    };

    private int Say(IslemGecmisiFiltre f) => db.IslemKayitlari.Filtrele(f).Count();

    [Fact]
    public void Kisi_rol_islem_ip_ve_tarihe_gore_filtrelenir()
    {
        Assert.Equal(4, Say(new()));
        Assert.Equal(1, Say(new() { Kisi = "konyayazilim" }));
        Assert.Equal(1, Say(new() { Rol = Rol.Komisyon }));
        Assert.Equal(1, Say(new() { Islem = "Defter günü" }));
        Assert.Equal(1, Say(new() { Ip = "203.0.113" }));
        Assert.Equal(2, Say(new() { Baslangic = new(2026, 12, 2), Bitis = new(2026, 12, 3) }));
        Assert.Equal(3, Say(new() { Hedef = "233301047" }));
        Assert.Equal(1, Say(new() { SadeceBasarisiz = true }));
    }

    [Fact]
    public async Task Staj_dosyasinin_gecmisi_yeniden_eskiye_gelir()
    {
        var gecmis = await IslemGecmisiSorgusu.StajinGecmisiAsync(db, 5);
        Assert.Equal(2, gecmis.Count);
        Assert.Equal("Burak Öztürk", gecmis[0].AdSoyad);
    }

    [Fact]
    public void Islem_adlari_parametreye_gore_belirlenir()
    {
        Assert.Equal("Evrak onaylandı", IslemAdlari.Bul("Komisyon/Basvurular/EvrakKarar", new Dictionary<string, object?> { ["onay"] = true }));
        Assert.Equal("Evrak reddedildi", IslemAdlari.Bul("Komisyon/Basvurular/EvrakKarar", new Dictionary<string, object?> { ["onay"] = false }));
        Assert.Equal("Başvuru kararı verildi: Onaylandı",
            IslemAdlari.Bul("Komisyon/Basvurular/Karar", new Dictionary<string, object?> { ["sonuc"] = KararSonucu.Onaylandi }));
        Assert.Equal("3 defter günü toplu onaylandı (e-imza)",
            IslemAdlari.Bul("Sorumlu/Defter/TopluOnay", new Dictionary<string, object?> { ["gunIdleri"] = new[] { 1, 2, 3 } }));
        Assert.Equal("Çıkış yapıldı", IslemAdlari.Bul("/Hesap/Cikis", new Dictionary<string, object?>()));
        // Adı tanımlanmamış yeni bir işlem de kaydedilir
        Assert.Equal("Ogrenci · Yeni · Eylem", IslemAdlari.Bul("Ogrenci/Yeni/Eylem", new Dictionary<string, object?>()));
    }
}
