using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Controllers;

// "Dosyalar" bölümündeki herkese açık belgeler (giriş gerekmez)
[AllowAnonymous]
public class BelgeController(StajDbContext db, DosyaServisi dosyalar) : Controller
{
    // PDF'ler tarayıcıda açılır, Word/Excel dosyaları indirilir
    public async Task<IActionResult> Indir(int id)
    {
        var belge = await db.Belgeler.AsNoTracking().FirstOrDefaultAsync(b => b.BelgeID == id && b.YayindaMi);
        if (belge is null || !dosyalar.VarMi(belge.DosyaYolu)) return NotFound();

        var baslik = new ContentDispositionHeaderValue(belge.IcerikTipi == "application/pdf" ? "inline" : "attachment");
        baslik.SetHttpFileName(belge.DosyaAdi);
        Response.Headers.ContentDisposition = baslik.ToString();
        return PhysicalFile(dosyalar.TamYol(belge.DosyaYolu), belge.IcerikTipi);
    }
}
