using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Infrastructure;

public static class SorguUzantilari
{
    // Komisyonun inceleyeceği, rapor teslimi sonrası durumlar
    public static readonly BasvuruDurumu[] DegerlendirmeDurumlari =
        [BasvuruDurumu.RaporTeslimEdildi, BasvuruDurumu.Degerlendirmede];

    public static IQueryable<BasvuruSatiri> SatiraDonustur(this IQueryable<StajBasvurusu> q) =>
        q.Select(b => new BasvuruSatiri(
            b.BasvuruID,
            b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad,
            b.Ogrenci.OgrenciNo,
            b.Firma.FirmaAdi,
            b.StajAsamasi,
            b.Durum,
            b.BaslangicTarihi,
            b.BitisTarihi,
            b.Donem.AkademikYil + " " + (b.Donem.DonemTipi == DonemTipi.Yaz ? "Yaz" : b.Donem.DonemTipi == DonemTipi.Guz ? "Güz" : "Bahar")));

    // Detay sayfalarında gereken tüm ilişkili verilerle birlikte başvuru
    public static IQueryable<StajBasvurusu> DetayliBasvuru(this IQueryable<StajBasvurusu> q) =>
        q.Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
         .Include(b => b.Firma)
         .Include(b => b.Sorumlu).ThenInclude(s => s!.Kullanici)
         .Include(b => b.Donem)
         .Include(b => b.Evraklar).ThenInclude(e => e.EvrakTipi)
         .Include(b => b.Evraklar).ThenInclude(e => e.YukleyenKullanici)
         .Include(b => b.DefterGunleri).ThenInclude(g => g.Ekler)
         .Include(b => b.DefterGunleri).ThenInclude(g => g.Imza)
         .Include(b => b.IsyeriDegerlendirmesi).ThenInclude(d => d!.Imza)
         .Include(b => b.Kararlar).ThenInclude(k => k.Uye).ThenInclude(u => u.Kullanici)
         .Include(b => b.Itirazlar)
         .Include(b => b.Duzenlemeler).ThenInclude(d => d.Kullanici)
         .Include(b => b.Izinler)
         .AsSplitQuery();

    // Kullanıcının bu başvuruyu görme yetkisi var mı?
    public static bool ErisebilirMi(this ClaimsPrincipal u, StajBasvurusu b) => u.Rol() switch
    {
        Rol.Komisyon => true,
        Rol.Ogrenci => b.OgrenciID == u.ProfilID(),
        Rol.IsyeriSorumlusu => b.SorumluID == u.ProfilID(),
        // KPTO yalnızca sigorta ve ödeme evraklarını görür (bkz. EvrakGorebilirMi)
        Rol.Kpto => true,
        // Bölüm başkanı tüm stajları salt okunur görür
        Rol.BolumBaskani => true,
        _ => false
    };

    // KPTO'nun görebildiği evraklar: sigorta, staj ücreti dekontu, izin belgesi ve Form 7 (iptalde sigorta çıkışı için)
    public static readonly string[] KptoEvraklari = [EvrakKodlari.Sgk, EvrakKodlari.Dekont, EvrakKodlari.Izin, EvrakKodlari.Form7];

    // Öğrenci, iş yerinin gizli gönderdiği formları (Form 3, Form 4) göremez
    public static bool EvrakGorebilirMi(this ClaimsPrincipal u, StajEvraki e) => u.Rol() switch
    {
        Rol.Ogrenci => !EvrakKodlari.Gizli.Contains(e.EvrakTipi.Kod),
        Rol.Kpto => KptoEvraklari.Contains(e.EvrakTipi.Kod),
        _ => true
    };

    // Her evrak tipinin en son yüklenen kaydı
    public static IEnumerable<StajEvraki> GuncelEvraklar(this StajBasvurusu b) =>
        b.Evraklar.GroupBy(e => e.EvrakTipiID).Select(g => g.OrderByDescending(e => e.YuklenmeTarihi).First())
         .OrderBy(e => e.EvrakTipi.Sira);
}
