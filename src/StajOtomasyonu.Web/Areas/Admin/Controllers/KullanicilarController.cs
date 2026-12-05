using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.AdminPaneli.Controllers;

// Tüm hesap türleri için ortak işlemler: şifre sıfırlama ve aktif/pasif yapma
[Area("Admin")]
[Authorize(Roles = Roller.Komisyon)]
public class KullanicilarController(StajDbContext db, IPasswordHasher<Kullanici> hasher) : Controller
{
    [HttpPost]
    public async Task<IActionResult> SifreSifirla(int id, string? donus)
    {
        var k = await db.Kullanicilar.FindAsync(id);
        if (k is null) return NotFound();

        var sifre = Dogrulama.GeciciSifreUret();
        k.SifreHash = hasher.HashPassword(k, sifre);
        k.SifreDegistirmeliMi = true;
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{k.AdSoyad} ({k.Email}) için geçici şifre: {sifre} — Kullanıcı ilk girişte şifresini değiştirmek zorundadır. Bu şifre yalnızca şimdi gösterilir.";
        return Geri(donus);
    }

    [HttpPost]
    public async Task<IActionResult> Aktiflik(int id, string? donus)
    {
        var k = await db.Kullanicilar.FindAsync(id);
        if (k is null) return NotFound();
        if (k.KullaniciID == User.KullaniciID())
        {
            TempData["Hata"] = "Kendi hesabınızı pasife alamazsınız.";
            return Geri(donus);
        }

        k.AktifMi = !k.AktifMi;
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{k.AdSoyad} hesabı {(k.AktifMi ? "aktifleştirildi" : "pasife alındı")}.";
        return Geri(donus);
    }

    private IActionResult Geri(string? donus) =>
        !string.IsNullOrEmpty(donus) && Url.IsLocalUrl(donus) ? LocalRedirect(donus) : RedirectToAction("Index", "Panel", new { area = "Komisyon" });

    // ---- Diğer controller'ların kullandığı yardımcılar ----

    // Yeni hesap oluşturur; oluşan geçici şifreyi döndürür
    public static (Kullanici Kullanici, string Sifre) HesapOlustur(HesapFormu f, Rol rol, IPasswordHasher<Kullanici> hasher)
    {
        var k = new Kullanici
        {
            Email = f.Email.Trim().ToLowerInvariant(), Rol = rol, Ad = AdBicimi(rol, f.Ad), Soyad = AdBicimi(rol, f.Soyad),
            Telefon = string.IsNullOrWhiteSpace(f.Telefon) ? null : f.Telefon.Trim(), SifreDegistirmeliMi = true
        };
        var sifre = Dogrulama.GeciciSifreUret();
        k.SifreHash = hasher.HashPassword(k, sifre);
        return (k, sifre);
    }

    private static string AdBicimi(Rol rol, string metin) =>
        Dogrulama.KisiRoluMu(rol) ? Dogrulama.AdDuzelt(metin) : metin.Trim();

    public static void HesapGuncelle(Kullanici k, HesapFormu f)
    {
        k.Email = f.Email.Trim().ToLowerInvariant();
        k.Ad = AdBicimi(k.Rol, f.Ad);
        k.Soyad = AdBicimi(k.Rol, f.Soyad);
        k.Telefon = string.IsNullOrWhiteSpace(f.Telefon) ? null : f.Telefon.Trim();
    }

    public static Task<bool> EmailKullaniliyorMuAsync(StajDbContext db, string email, int? haricKullaniciId) =>
        db.Kullanicilar.AnyAsync(k => k.Email == email.Trim().ToLower() && k.KullaniciID != haricKullaniciId);
}
