using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Controllers;

// Yüklenen dosyalar yalnızca bu controller üzerinden, yetki kontrolüyle verilir
[Authorize]
public class DosyaController(StajDbContext db, DosyaServisi dosyalar) : Controller
{
    // /Dosya/Evrak/5          -> tarayıcıda açar
    // /Dosya/Evrak/5?indir=true -> indirir
    public async Task<IActionResult> Evrak(int id, bool indir = false)
    {
        var evrak = await db.StajEvraklari.Include(e => e.EvrakTipi).Include(e => e.Basvuru)
            .AsNoTracking().FirstOrDefaultAsync(e => e.EvrakID == id);
        if (evrak is null) return NotFound();
        if (!User.ErisebilirMi(evrak.Basvuru) || !User.EvrakGorebilirMi(evrak)) return Forbid();

        return DosyaGonder(evrak.DosyaYolu, evrak.IcerikTipi, evrak.DosyaAdi, indir);
    }

    // Staj defteri günlerine eklenen görseller/belgeler
    public async Task<IActionResult> Ek(int id, bool indir = false)
    {
        var ek = await db.DefterEkleri.Include(e => e.Gun).ThenInclude(g => g.Basvuru)
            .AsNoTracking().FirstOrDefaultAsync(e => e.EkID == id);
        if (ek is null) return NotFound();
        if (!User.ErisebilirMi(ek.Gun.Basvuru) || User.Rol() == Rol.Kpto) return Forbid();

        var tip = Path.GetExtension(ek.DosyaYolu).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };
        return DosyaGonder(ek.DosyaYolu, tip, ek.DosyaAdi, indir);
    }

    // Staj defteri gününün rapor sayfası (PDF)
    public async Task<IActionResult> Sayfa(int id, bool indir = false)
    {
        var gun = await db.StajDefteriGunleri.Include(g => g.Basvuru).AsNoTracking().FirstOrDefaultAsync(g => g.GunID == id);
        if (gun?.SayfaDosyaYolu is null) return NotFound();
        if (!User.ErisebilirMi(gun.Basvuru) || User.Rol() == Rol.Kpto) return Forbid();
        return DosyaGonder(gun.SayfaDosyaYolu, "application/pdf", gun.SayfaDosyaAdi ?? $"rapor-sayfasi-{gun.GunNo}.pdf", indir);
    }

    // Firma havuzundaki ilana başvururken yüklenen özgeçmiş: başvuran öğrenci, ilanın firmasındaki sorumlular ve komisyon görür
    public async Task<IActionResult> IlanCv(int id, bool indir = false)
    {
        var b = await db.IlanBasvurulari.Include(x => x.Ilan).AsNoTracking().FirstOrDefaultAsync(x => x.IlanBasvuruID == id);
        if (b?.CvDosyaYolu is null) return NotFound();

        var izinli = User.Rol() switch
        {
            Rol.Ogrenci => b.OgrenciID == User.ProfilID(),
            Rol.IsyeriSorumlusu => await db.IsyeriSorumlulari.AnyAsync(s => s.SorumluID == User.ProfilID() && s.FirmaID == b.Ilan.FirmaID),
            Rol.Komisyon => true,
            _ => false
        };
        if (!izinli) return Forbid();
        return DosyaGonder(b.CvDosyaYolu, "application/pdf", b.CvDosyaAdi ?? "ozgecmis.pdf", indir);
    }

    // KPTO'nun komisyona gönderdiği SGK işe giriş listesi (Excel)
    public async Task<IActionResult> SgkListesi(int id)
    {
        if (User.Rol() is not (Rol.Komisyon or Rol.Kpto or Rol.BolumBaskani)) return Forbid();
        var l = await db.SgkListeleri.AsNoTracking().FirstOrDefaultAsync(x => x.SgkListesiID == id);
        if (l is null) return NotFound();
        return DosyaGonder(l.DosyaYolu, ExcelTablosu.IcerikTipi, l.DosyaAdi, indir: true);
    }

    private IActionResult DosyaGonder(string goreliYol, string icerikTipi, string dosyaAdi, bool indir)
    {
        if (!dosyalar.VarMi(goreliYol))
            return NotFound("Dosya sunucuda bulunamadı.");

        var baslik = new ContentDispositionHeaderValue(indir ? "attachment" : "inline");
        baslik.SetHttpFileName(dosyaAdi);
        Response.Headers.ContentDisposition = baslik.ToString();
        return PhysicalFile(dosyalar.TamYol(goreliYol), icerikTipi);
    }
}
