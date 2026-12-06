using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// SistemAyarlari tablosundaki değerlerin tipli hali
public record StajAyarlari(
    int Staj1Gun,
    int Staj2Gun,
    int MinYariyil,
    int MinBasvuruOnceHafta,
    int DersDonemiMinHaftalikGun,
    int IptalSuresiGun,
    int ItirazSuresiGun,
    int DefterMinKarakter,
    int MaxDosyaMB,
    string[] Uzantilar,
    string BolumKodu = Dogrulama.VarsayilanBolumKodu,
    int SgkHatirlatmaGun = 3,
    int SgkCikisSuresiGun = 10,
    int Staj2MinYariyil = 6,
    int StajMaxGun = 30)
{
    public int GerekenGun(StajAsamasi a) => a == StajAsamasi.Staj1 ? Staj1Gun : Staj2Gun;
    public int ToplamGerekenGun => Staj1Gun + Staj2Gun;
}

public class AyarServisi(StajDbContext db)
{
    public async Task<StajAyarlari> GetirAsync()
    {
        var d = await db.SistemAyarlari.AsNoTracking().ToDictionaryAsync(a => a.Anahtar, a => a.Deger);
        int Sayi(string anahtar, int varsayilan) =>
            d.TryGetValue(anahtar, out var s) && int.TryParse(s, out var x) ? x : varsayilan;

        var uzantilar = (d.GetValueOrDefault("IzinVerilenUzantilar") ?? ".pdf,.jpg,.jpeg,.png")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(u => u.ToLowerInvariant())
            .ToArray();

        return new StajAyarlari(
            Sayi("Staj1GunSayisi", 20),
            Sayi("Staj2GunSayisi", 20),
            Sayi("MinTamamlananYariyil", 4),
            Sayi("MinBasvuruOnceHafta", 4),
            Sayi("DersDonemiMinHaftalikGun", 3),
            Sayi("IptalBildirimSuresiGun", 7),
            Sayi("ItirazSuresiGun", 7),
            Sayi("DefterMinKarakter", 200),
            Sayi("MaxDosyaBoyutuMB", 10),
            uzantilar,
            d.GetValueOrDefault("BolumKodu") is { Length: > 0 } kod ? kod : Dogrulama.VarsayilanBolumKodu,
            Sayi("SgkHatirlatmaGun", 3),
            Sayi("SgkCikisSuresiGun", 10),
            Sayi("Staj2MinTamamlananYariyil", 6),
            Sayi("StajMaxGun", 30));
    }

    public async Task<HashSet<DateOnly>> TatillerAsync() =>
        (await db.ResmiTatiller.Select(t => t.Tarih).ToListAsync()).ToHashSet();
}
