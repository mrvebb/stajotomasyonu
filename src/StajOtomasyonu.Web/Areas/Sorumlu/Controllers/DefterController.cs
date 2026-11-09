using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.SorumluPaneli.Controllers;

// Sorumlu, staj defteri günlerini e-imza ile onaylar veya düzeltme ister. Her onayda e-postasına
// gönderilen doğrulama kodunu girer; kod veritabanındaki kayıtla eşleşmezse onay verilmez.
// Günlük onay, Bölüm Esasları 5-b'deki "Form 3 yetkili kişiye günlük olarak onaylatılmalıdır" kuralının karşılığıdır.
// Devam durumunu (geldi / gelmedi / izinli / raporlu) öğrenci değil sorumlu belirler.
[Area("Sorumlu")]
[Authorize(Roles = Roller.IsyeriSorumlusu)]
public class DefterController(StajDbContext db, BildirimServisi bildirim, EImzaServisi eImza, OnayKoduServisi onayKodu,
    AyarServisi ayarServisi) : Controller
{
    private int SorumluID => User.ProfilID();
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // Stajyerin hiç yazmadığı geçmiş iş günleri (bugün hariç): sorumlu bunları "Gelmedi" olarak işaretleyebilir
    public record EksikGun(int BasvuruID, string OgrenciAdSoyad, int GunNo, DateOnly Tarih);

    private async Task<List<EksikGun>> EksikGunlerAsync(int? basvuruId)
    {
        var stajlar = await db.StajBasvurulari
            .Where(b => b.SorumluID == SorumluID && b.Durum == BasvuruDurumu.DevamEdiyor && (basvuruId == null || b.BasvuruID == basvuruId))
            .Select(b => new
            {
                b.BasvuruID, Ad = b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad, b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi,
                Yazilan = b.DefterGunleri.Select(g => g.Tarih).ToList()
            }).AsNoTracking().ToListAsync();
        var tatiller = await ayarServisi.TatillerAsync();
        return stajlar.SelectMany(s => IsGunuHesaplayici.IsGunleri(s.BaslangicTarihi, s.BitisTarihi, s.CumartesiDahilMi, tatiller)
                .Select((t, i) => new EksikGun(s.BasvuruID, s.Ad, i + 1, t))
                .Where(g => g.Tarih < Bugun && !s.Yazilan.Contains(g.Tarih)))
            .OrderBy(g => g.OgrenciAdSoyad).ThenBy(g => g.Tarih)
            .ToList();
    }

    public async Task<IActionResult> Index(int? basvuruId, bool tumu = false)
    {
        var q = db.StajDefteriGunleri
            .Where(g => g.Basvuru.SorumluID == SorumluID && g.Basvuru.Durum == BasvuruDurumu.DevamEdiyor);
        if (basvuruId is int id) q = q.Where(g => g.BasvuruID == id);
        if (!tumu) q = q.Where(g => g.SorumluOnayi == GunOnayDurumu.Bekliyor);

        var gunler = await q.Include(g => g.Ekler).Include(g => g.Imza)
            .Include(g => g.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .OrderBy(g => g.Basvuru.OgrenciID).ThenBy(g => g.Tarih)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.BasvuruId = basvuruId;
        ViewBag.Tumu = tumu;
        ViewBag.Stajyerler = await db.StajBasvurulari
            .Where(b => b.SorumluID == SorumluID && b.Durum == BasvuruDurumu.DevamEdiyor)
            .Select(b => new { b.BasvuruID, Ad = b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad })
            .ToDictionaryAsync(x => x.BasvuruID, x => x.Ad);
        ViewBag.EksikGunler = await EksikGunlerAsync(basvuruId);
        return View(gunler);
    }

    // Öğrencinin hiç doldurmadığı bir geçmiş günü sorumlu "Gelmedi" olarak kaydeder ve e-imzalar
    [HttpPost]
    public async Task<IActionResult> Gelmedi(int basvuruId, DateOnly tarih, string? kod)
    {
        var eksik = (await EksikGunlerAsync(basvuruId)).FirstOrDefault(g => g.Tarih == tarih);
        if (eksik is null)
        {
            TempData["Hata"] = "Bu gün işaretlenemez: stajyer o günü zaten yazmış, gün henüz geçmemiş ya da staj sizin sorumluluğunuzda değil.";
            return GeriDon();
        }
        if (await KodDogrulaAsync(kod) is not { } onay) return GeriDon();

        var gun = new StajDefteriGunu
        {
            BasvuruID = basvuruId, GunNo = eksik.GunNo, Tarih = tarih, DevamDurumu = DevamDurumu.Gelmedi,
            CalismaKonusu = "Devamsızlık", Icerik = "Öğrenci bu gün staja gelmedi (işyeri sorumlusu kaydı)."
        };
        db.StajDefteriGunleri.Add(gun);
        await db.SaveChangesAsync(); // e-imza özeti için günün kimliği gerekir

        gun.Basvuru = await db.StajBasvurulari.FirstAsync(b => b.BasvuruID == basvuruId);
        Imzala(gun, onay);
        await bildirim.OgrenciyeAsync(gun.Basvuru.OgrenciID, "Devamsızlık kaydedildi",
            $"İşyeri sorumlunuz {tarih:dd.MM.yyyy} ({eksik.GunNo}. gün) için \"Gelmedi\" kaydı girdi.",
            $"/Ogrenci/Defter?basvuruId={basvuruId}");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{eksik.OgrenciAdSoyad} – {tarih:dd.MM.yyyy} \"Gelmedi\" olarak e-imza ile kaydedildi.";
        return GeriDon();
    }

    [HttpPost]
    public async Task<IActionResult> Onayla(int gunId, DevamDurumu devamDurumu, string? kod)
    {
        var gun = await KendiGunuAsync(gunId);
        if (gun is null) return NotFound();
        if (await KodDogrulaAsync(kod) is not { } onay) return GeriDon();

        gun.DevamDurumu = devamDurumu; // Sorumlu devam bilgisini düzeltebilir (imzalanan içeriğe dahildir)
        Imzala(gun, onay);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{gun.Basvuru.Ogrenci.Kullanici.AdSoyad} – {gun.Tarih:dd.MM.yyyy} e-imza ile onaylandı. İmza kodu: {gun.Imza!.KisaKod}";
        return GeriDon();
    }

    [HttpPost]
    public async Task<IActionResult> TopluOnay(int[] gunIdleri, string? kod)
    {
        var gunler = await db.StajDefteriGunleri.Include(g => g.Basvuru)
            .Where(g => gunIdleri.Contains(g.GunID) && g.Basvuru.SorumluID == SorumluID
                        && g.Basvuru.Durum == BasvuruDurumu.DevamEdiyor && g.SorumluOnayi != GunOnayDurumu.Onaylandi)
            .ToListAsync();
        if (gunler.Count == 0)
        {
            TempData["Hata"] = "Onaylanacak gün seçmediniz.";
            return GeriDon();
        }
        // Tek kod, listelenen günlerin hepsini onaylar
        if (await KodDogrulaAsync(kod) is not { } onay) return GeriDon();

        foreach (var g in gunler)
            Imzala(g, onay);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{gunler.Count} gün e-imza ile onaylandı.";
        return GeriDon();
    }

    [HttpPost]
    public async Task<IActionResult> DuzeltmeIste(int gunId, string? not)
    {
        var gun = await KendiGunuAsync(gunId);
        if (gun is null) return NotFound();
        if (string.IsNullOrWhiteSpace(not))
        {
            TempData["Hata"] = "Öğrenciye neyi düzeltmesi gerektiğini yazınız.";
            return GeriDon();
        }

        gun.SorumluOnayi = GunOnayDurumu.DuzeltmeIstendi;
        gun.SorumluNotu = not.Trim()[..Math.Min(1000, not.Trim().Length)];
        gun.OnayTarihi = null;
        await bildirim.OgrenciyeAsync(gun.Basvuru.OgrenciID, "Staj defterinde düzeltme istendi",
            $"{gun.Tarih:dd.MM.yyyy} ({gun.GunNo}. gün): {gun.SorumluNotu}",
            $"/Ogrenci/Defter/Gun?basvuruId={gun.BasvuruID}&tarih={gun.Tarih:yyyy-MM-dd}");
        await db.SaveChangesAsync();
        TempData["Basari"] = "Düzeltme isteği öğrenciye iletildi.";
        return GeriDon();
    }

    // Günün içeriği (özet + rapor sayfası dosyası) özetlenip sorumlu adına imzalanır
    private void Imzala(StajDefteriGunu gun, OnayKodu onay)
    {
        var imza = eImza.Imzala(ImzaBelgeTuru.DefterGunu, gun.GunID, SorumluID, User.KullaniciID(), eImza.DefterGunuOzeti(gun),
            HttpContext.Connection.RemoteIpAddress?.ToString(), Request.Headers.UserAgent.ToString());
        imza.OnayKoduID = onay.OnayKoduID;
        db.ElektronikImzalar.Add(imza);
        gun.Imza = imza;
        gun.SorumluOnayi = GunOnayDurumu.Onaylandi;
        gun.SorumluNotu = null;
        gun.OnayTarihi = imza.ImzaTarihi;
    }

    // Girilen kod, sorumluya e-postayla gönderilen son kodla eşleştirilir; eşleşmezse onay verilmez
    private async Task<OnayKodu?> KodDogrulaAsync(string? kod)
    {
        var (sonuc, kayit) = await onayKodu.DogrulaAsync(User.KullaniciID(), kod);
        if (kayit is null)
            TempData["Hata"] = OnayKoduServisi.HataMesaji(sonuc) + " Onay verilmedi.";
        return kayit;
    }

    private Task<StajDefteriGunu?> KendiGunuAsync(int gunId) =>
        db.StajDefteriGunleri.Include(g => g.Basvuru).ThenInclude(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .FirstOrDefaultAsync(g => g.GunID == gunId && g.Basvuru.SorumluID == SorumluID && g.Basvuru.Durum == BasvuruDurumu.DevamEdiyor);

    private IActionResult GeriDon()
    {
        var onceki = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(onceki, UriKind.Absolute, out var uri) && Url.IsLocalUrl(uri.PathAndQuery))
            return LocalRedirect(uri.PathAndQuery);
        return RedirectToAction(nameof(Index));
    }
}
