using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Controllers;

// Rapor çıktısındaki e-imza kodunun doğrulanması (giriş gerekmez; komisyon veya herhangi biri kontrol edebilir)
[AllowAnonymous]
public class EImzaController(StajDbContext db, EImzaServisi eImza) : Controller
{
    public async Task<IActionResult> Dogrula(string? kod)
    {
        var vm = new ImzaDogrulamaViewModel { Kod = EImzaServisi.KoduDuzenle(kod), Arandi = !string.IsNullOrWhiteSpace(kod) };
        if (vm.Kod.Length == 0) return View(vm);

        var imza = await db.ElektronikImzalar.Include(i => i.Sorumlu).ThenInclude(s => s.Kullanici).Include(i => i.Sorumlu).ThenInclude(s => s.Firma)
            .AsNoTracking().FirstOrDefaultAsync(i => i.KisaKod == vm.Kod);
        if (imza is null) return View(vm);

        vm.Bulundu = true;
        vm.ImzaGecerli = eImza.ImzaGecerliMi(imza);
        vm.Imzalayan = $"{imza.Sorumlu.Kullanici.AdSoyad}{(string.IsNullOrEmpty(imza.Sorumlu.Unvan) ? "" : $", {imza.Sorumlu.Unvan}")}";
        vm.Firma = imza.Sorumlu.Firma.FirmaAdi;
        vm.ImzaTarihi = imza.ImzaTarihi;
        vm.BelgeTuru = imza.BelgeTuru;

        if (imza.BelgeTuru == ImzaBelgeTuru.DefterGunu)
        {
            var gun = await db.StajDefteriGunleri.Include(g => g.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
                .AsNoTracking().FirstOrDefaultAsync(g => g.GunID == imza.KayitID);
            if (gun is not null)
            {
                vm.Belge = $"{gun.Basvuru.StajAsamasi.GorunenAd()} defteri · {gun.GunNo}. gün ({gun.Tarih:dd.MM.yyyy}) · {gun.CalismaKonusu}";
                vm.Ogrenci = Maskele(gun.Basvuru.Ogrenci.Kullanici.Ad, gun.Basvuru.Ogrenci.Kullanici.Soyad, gun.Basvuru.Ogrenci.OgrenciNo);
                // İmza bu güne hâlâ bağlı mı ve içerik imzadan sonra değişmiş mi?
                vm.IcerikDegismedi = gun.ImzaID == imza.ImzaID && eImza.DefterGunuOzeti(gun) == imza.IcerikOzeti;
            }
        }
        else
        {
            var d = await db.IsyeriDegerlendirmeleri.Include(x => x.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
                .AsNoTracking().FirstOrDefaultAsync(x => x.DegerlendirmeID == imza.KayitID);
            if (d is not null)
            {
                // Form 4 gizlidir: yalnızca formun varlığı ve bütünlüğü gösterilir, içeriği gösterilmez
                vm.Belge = $"{d.Basvuru.StajAsamasi.GorunenAd()} - Staj Değerlendirme Formu (Form 4, içeriği gizlidir)";
                vm.Ogrenci = Maskele(d.Basvuru.Ogrenci.Kullanici.Ad, d.Basvuru.Ogrenci.Kullanici.Soyad, d.Basvuru.Ogrenci.OgrenciNo);
                vm.IcerikDegismedi = d.ImzaID == imza.ImzaID && EImzaServisi.Form4Ozeti(d) == imza.IcerikOzeti;
            }
        }
        return View(vm);
    }

    // Herkese açık sayfada öğrencinin kimliği tam gösterilmez: "Me*** Bi*** (2333*****)"
    private static string Maskele(string ad, string soyad, string no) =>
        $"{Kisalt(ad)} {Kisalt(soyad)} ({(no.Length > 4 ? no[..4] + new string('*', no.Length - 4) : no)})";

    private static string Kisalt(string s) => s.Length <= 2 ? s : s[..2] + "***";
}

public class ImzaDogrulamaViewModel
{
    public string Kod { get; set; } = "";
    public bool Arandi { get; set; }
    public bool Bulundu { get; set; }
    public bool ImzaGecerli { get; set; }
    public bool IcerikDegismedi { get; set; }
    public string? Imzalayan { get; set; }
    public string? Firma { get; set; }
    public DateTime ImzaTarihi { get; set; }
    public ImzaBelgeTuru BelgeTuru { get; set; }
    public string? Belge { get; set; }
    public string? Ogrenci { get; set; }
}
