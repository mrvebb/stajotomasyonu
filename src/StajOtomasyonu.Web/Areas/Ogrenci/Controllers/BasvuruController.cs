using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Areas.OgrenciPaneli.Controllers;

[Area("Ogrenci")]
[Authorize(Roles = Roller.Ogrenci)]
public class BasvuruController(
    StajDbContext db,
    AyarServisi ayarServisi,
    DosyaServisi dosyalar,
    BasvuruKurallari kurallar,
    BildirimServisi bildirim,
    AnketServisi anketServisi,
    IPasswordHasher<Kullanici> hasher) : Controller
{
    private int OgrenciID => User.ProfilID();
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // ---------------- Liste ----------------

    public async Task<IActionResult> Index()
    {
        var basvurular = await db.StajBasvurulari
            .Where(b => b.OgrenciID == OgrenciID)
            .Include(b => b.Firma).Include(b => b.Donem)
            .OrderByDescending(b => b.OlusturmaTarihi)
            .AsNoTracking()
            .ToListAsync();
        return View(basvurular);
    }

    // ---------------- Yeni / Düzenle ----------------

    // firmaId / departman: Firma Havuzu'ndan gelindiğinde form önceden doldurulur.
    // ilanBasvuruId: firmanın kabul ettiği ilan başvurusundan gelindiğinde firma, sorumlu, departman ve staj türü doldurulur.
    public async Task<IActionResult> Yeni(int? firmaId = null, string? departman = null, int? ilanBasvuruId = null)
    {
        var ayar = await ayarServisi.GetirAsync();
        var ogrenci = await db.Ogrenciler.AsNoTracking().FirstAsync(o => o.OgrenciID == OgrenciID);
        if (ogrenci.TamamlananYariyil < ayar.MinYariyil)
        {
            TempData["Hata"] = $"Staj başvurusu yapabilmek için en az {ayar.MinYariyil} yarıyıl tamamlamış olmanız gerekir (Yönerge Madde 5-c). Tamamladığınız yarıyıl: {ogrenci.TamamlananYariyil}.";
            return RedirectToAction(nameof(Index));
        }

        // Aynı staja aynı anda birden fazla başvuru yapılamaz: form doldurulmadan önce mevcut başvuruya yönlendirilir
        var aktifler = await db.StajBasvurulari.Where(b => b.OgrenciID == OgrenciID && !Durumlar.Pasif.Contains(b.Durum)).AsNoTracking().ToListAsync();
        if (BasvuruKurallari.YeniBasvuruyuEngelleyen(aktifler) is { } engel)
        {
            TempData["Hata"] = BasvuruKurallari.AyniAsamaMesaji(engel);
            return RedirectToAction(nameof(Detay), new { id = engel.BasvuruID });
        }

        // Staj 1 komisyonca onaylandıysa (devam ediyor veya bitti) varsayılan olarak Staj 2 önerilir
        var staj1Onayli = aktifler.Any(b => b.StajAsamasi == StajAsamasi.Staj1);
        var vm = new BasvuruFormViewModel { StajAsamasi = staj1Onayli ? StajAsamasi.Staj2 : StajAsamasi.Staj1 };
        if (firmaId is int fid && await db.Firmalar.AnyAsync(f => f.FirmaID == fid && f.OnayDurumu != FirmaOnayDurumu.UygunDegil))
            vm.FirmaID = fid;
        if (!string.IsNullOrWhiteSpace(departman))
            vm.Departman = departman.Trim()[..Math.Min(100, departman.Trim().Length)];
        if (ilanBasvuruId is int ibId
            && await db.IlanBasvurulari.Include(x => x.Ilan).AsNoTracking()
                .FirstOrDefaultAsync(x => x.IlanBasvuruID == ibId && x.OgrenciID == OgrenciID && x.Durum == IlanBasvuruDurumu.KabulEdildi) is { } kabul)
        {
            vm.IlanBasvuruID = kabul.IlanBasvuruID;
            vm.FirmaID = kabul.Ilan.FirmaID;
            vm.SorumluID = kabul.CevaplayanSorumluID ?? kabul.Ilan.SorumluID;
            vm.Departman = kabul.Ilan.Departman;
            if (kabul.Ilan.StajTuru is StajTuru tur) vm.StajTuru = tur;
            TempData["Bilgi"] = $"Kurum, \"{kabul.Ilan.Baslik}\" ilanına başvurunuzu kabul etti. Kurum ve iş yeri sorumlusu bilgileri dolduruldu; dönemi, tarihleri ve evrakları tamamlayınız.";
        }
        await ListeleriDoldurAsync(vm, ayar);
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Yeni(BasvuruFormViewModel vm) => await KaydetAsync(vm, null);

    public async Task<IActionResult> Duzenle(int id)
    {
        var b = await KendiBasvurusuAsync(id);
        if (b is null) return NotFound();
        if (!DuzenlenebilirMi(b))
        {
            TempData["Hata"] = "Bu başvuru bu aşamada düzenlenemez (staj başladıktan sonra bilgiler değiştirilemez).";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var vm = new BasvuruFormViewModel
        {
            BasvuruID = b.BasvuruID, DonemID = b.DonemID, StajAsamasi = b.StajAsamasi, StajTuru = b.StajTuru, SigortaBeyani = b.SigortaBeyani,
            DevamZorunluDersYok = b.DevamZorunluDersYok,
            FirmaID = b.FirmaID, SorumluID = b.SorumluID, Departman = b.Departman,
            BaslangicTarihi = b.BaslangicTarihi, BitisTarihi = b.BitisTarihi, CumartesiDahilMi = b.CumartesiDahilMi,
            GonderimSonrasi = Durumlar.GonderimSonrasiDuzenlenebilir.Contains(b.Durum), Durum = b.Durum
        };
        await ListeleriDoldurAsync(vm, await ayarServisi.GetirAsync());
        return View("Form", vm);
    }

    [HttpPost]
    public async Task<IActionResult> Duzenle(int id, BasvuruFormViewModel vm)
    {
        var b = await KendiBasvurusuAsync(id);
        if (b is null) return NotFound();
        if (!DuzenlenebilirMi(b)) return RedirectToAction(nameof(Detay), new { id });
        vm.BasvuruID = id;
        vm.Durum = b.Durum;
        vm.GonderimSonrasi = Durumlar.GonderimSonrasiDuzenlenebilir.Contains(b.Durum);
        if (vm.GonderimSonrasi)
        {
            // Gönderilmiş başvuruda dönem, aşama ve firma değiştirilemez (değişecekse başvuru iptal edilip yenisi yapılır)
            vm.DonemID = b.DonemID;
            vm.StajAsamasi = b.StajAsamasi;
            vm.FirmaID = b.FirmaID;
            vm.YeniFirmaMi = false;
            ModelState.Remove(nameof(vm.DonemID));
            ModelState.Remove(nameof(vm.FirmaID));
        }
        return await KaydetAsync(vm, b);
    }

    private static bool DuzenlenebilirMi(StajBasvurusu b) =>
        Durumlar.Duzenlenebilir.Contains(b.Durum) || Durumlar.GonderimSonrasiDuzenlenebilir.Contains(b.Durum);

    private async Task<IActionResult> KaydetAsync(BasvuruFormViewModel vm, StajBasvurusu? basvuru)
    {
        var ayar = await ayarServisi.GetirAsync();

        // Gönderilmiş başvuruda düzenlemeden önceki bilgiler: değişenler kaydedilip komisyona/KPTO'ya gösterilir
        var gonderimSonrasi = basvuru is not null && Durumlar.GonderimSonrasiDuzenlenebilir.Contains(basvuru.Durum);
        var eskiOzet = gonderimSonrasi
            ? DuzenlemeOzeti(basvuru!, await db.IsyeriSorumlulari.Where(s => s.SorumluID == basvuru!.SorumluID)
                .Select(s => s.Kullanici.Ad + " " + s.Kullanici.Soyad).FirstOrDefaultAsync())
            : null;

        async Task<IActionResult> FormuTekrarGoster()
        {
            await ListeleriDoldurAsync(vm, ayar);
            return View("Form", vm);
        }

        // ---- Form 2 ve SPAS: yeni başvuruda zorunlu, düzenlemede yüklenmemiş/reddedilmişse zorunlu ----
        // Alttan devam zorunluluğu olmadığını beyan eden öğrencide transkript de zorunludur (beyan ondan kontrol edilir)
        var ogrenci = await db.Ogrenciler.FirstAsync(o => o.OgrenciID == OgrenciID);
        var serbest = vm.DevamZorunluDersYok && BasvuruKurallari.SerbestStajHakki(ogrenci);
        var basvuruTipleri = await db.EvrakTipleri
            .Where(t => t.Kod == EvrakKodlari.Form2 || t.Kod == EvrakKodlari.Spas || t.Kod == EvrakKodlari.Transkript).ToListAsync();
        List<string> mevcutKodlar = basvuru is null ? [] : await db.StajEvraklari
            .Where(e => e.BasvuruID == basvuru.BasvuruID && e.Durum != EvrakDurumu.Reddedildi)
            .Select(e => e.EvrakTipi.Kod).ToListAsync();
        var yuklenecekler = new List<(EvrakTipi Tip, IFormFile Dosya)>();
        foreach (var (kod, dosya, alan) in new[]
                 {
                     (EvrakKodlari.Form2, vm.Form2Dosya, nameof(vm.Form2Dosya)),
                     (EvrakKodlari.Spas, vm.SpasDosya, nameof(vm.SpasDosya)),
                     (EvrakKodlari.Transkript, vm.TranskriptDosya, nameof(vm.TranskriptDosya))
                 })
        {
            if (kod == EvrakKodlari.Transkript && !serbest) continue;
            var tip = basvuruTipleri.First(t => t.Kod == kod);
            if (dosya is null || dosya.Length == 0)
            {
                if (!mevcutKodlar.Contains(kod)) ModelState.AddModelError(alan, $"{tip.Ad} yüklemeniz gerekir.");
            }
            else if (await dosyalar.DogrulaAsync(dosya, ayar) is string hata)
                ModelState.AddModelError(alan, $"{tip.Ad}: {hata}");
            else
                yuklenecekler.Add((tip, dosya));
        }

        if (!ModelState.IsValid)
            return await FormuTekrarGoster();

        // Serbest stajda dönem seçilmez ve açık dönem aranmaz; staj, başlangıç tarihinin dönemine kaydedilir
        var donem = serbest
            ? await kurallar.SerbestDonemAsync(vm.BaslangicTarihi!.Value)
            : await db.AkademikDonemler.FirstOrDefaultAsync(d => d.DonemID == vm.DonemID && d.AktifMi);
        if (donem is null)
        {
            ModelState.AddModelError(nameof(vm.DonemID), "Seçilen dönem başvuruya açık değil.");
            return await FormuTekrarGoster();
        }

        // ---- Firma ----
        Firma? firma;
        if (vm.YeniFirmaMi)
        {
            var ad = Dogrulama.BosluklariSadelestir(vm.FirmaAdi);
            firma = await db.Firmalar.FirstOrDefaultAsync(f => f.FirmaAdi == ad);
            if (firma is null)
            {
                firma = new Firma
                {
                    FirmaAdi = ad, FaaliyetAlani = vm.FaaliyetAlani!.Value, Sektor = vm.Sektor?.Trim(), Adres = vm.Adres!.Trim(),
                    FaaliyetAlaniDiger = vm.FaaliyetAlani == FaaliyetAlani.Diger ? vm.FaaliyetAlaniDiger?.Trim() : null,
                    Sehir = vm.YurtDisiMi ? vm.Sehir!.Trim() : Iller.Bul(vm.Sehir)!,
                    Ulke = vm.YurtDisiMi && !string.IsNullOrWhiteSpace(vm.Ulke) ? vm.Ulke.Trim() : "Türkiye",
                    YurtDisiMi = vm.YurtDisiMi, KurumTuru = vm.KurumTuru!.Value,
                    Telefon = vm.FirmaTelefon?.Trim(), Eposta = vm.FirmaEposta?.Trim(), OnayDurumu = FirmaOnayDurumu.Beklemede
                };
                db.Firmalar.Add(firma);
            }
        }
        else
        {
            firma = await db.Firmalar.FirstOrDefaultAsync(f => f.FirmaID == vm.FirmaID);
            if (firma is null)
            {
                ModelState.AddModelError(nameof(vm.FirmaID), "Seçilen kurum bulunamadı.");
                return await FormuTekrarGoster();
            }
        }

        // ---- İş yeri sorumlusu ----
        IsyeriSorumlusu? sorumlu;
        var yeniHesapAcildi = false;
        if (vm.YeniSorumluMu)
        {
            var email = vm.SorumluEmail!.Trim().ToLowerInvariant();
            var mevcut = await db.Kullanicilar.Include(k => k.IsyeriSorumlusu).FirstOrDefaultAsync(k => k.Email == email);
            if (mevcut is not null)
            {
                if (mevcut.IsyeriSorumlusu is null || (firma.FirmaID != 0 && mevcut.IsyeriSorumlusu.FirmaID != firma.FirmaID))
                {
                    ModelState.AddModelError(nameof(vm.SorumluEmail), "Bu e-posta adresi sistemde başka bir hesapta kayıtlı.");
                    return await FormuTekrarGoster();
                }
                sorumlu = mevcut.IsyeriSorumlusu;
            }
            else
            {
                var kullanici = new Kullanici
                {
                    Email = email, Rol = Rol.IsyeriSorumlusu, Ad = Dogrulama.AdDuzelt(vm.SorumluAd), Soyad = Dogrulama.AdDuzelt(vm.SorumluSoyad),
                    Telefon = vm.SorumluTelefon?.Trim(), SifreDegistirmeliMi = true
                };
                // Geçici şifre bilinmez; komisyon yönetim panelinden sıfırlayıp sorumluya iletir
                kullanici.SifreHash = hasher.HashPassword(kullanici, Dogrulama.GeciciSifreUret());
                sorumlu = new IsyeriSorumlusu
                {
                    Kullanici = kullanici, Firma = firma, Unvan = vm.SorumluUnvan?.Trim(), MezuniyetBolumu = vm.SorumluMezuniyet!.Value,
                    MezunUniversite = vm.SorumluUniversite!.Trim(), MezuniyetYili = vm.SorumluMezuniyetYili
                };
                db.IsyeriSorumlulari.Add(sorumlu);
                yeniHesapAcildi = true;
            }
        }
        else
        {
            sorumlu = await db.IsyeriSorumlulari.Include(s => s.Kullanici)
                .FirstOrDefaultAsync(s => s.SorumluID == vm.SorumluID && s.Kullanici.AktifMi);
            if (sorumlu is null || sorumlu.FirmaID != firma.FirmaID)
            {
                ModelState.AddModelError(nameof(vm.SorumluID), "Seçilen iş yeri sorumlusu bu kuruma ait değil.");
                return await FormuTekrarGoster();
            }
        }

        // ---- Başvuru ----
        var tatiller = await ayarServisi.TatillerAsync();
        var b = basvuru ?? new StajBasvurusu { OgrenciID = OgrenciID, Durum = BasvuruDurumu.Taslak };
        b.Donem = donem;
        if (donem.DonemID != 0) b.DonemID = donem.DonemID;
        b.StajAsamasi = vm.StajAsamasi;
        b.StajTuru = vm.StajTuru;
        b.SigortaBeyani = vm.SigortaBeyani;
        b.Firma = firma;
        b.FirmaID = firma.FirmaID;
        b.Sorumlu = sorumlu;
        b.Departman = vm.Departman.Trim();
        b.BaslangicTarihi = vm.BaslangicTarihi!.Value;
        b.BitisTarihi = vm.BitisTarihi!.Value;
        b.CumartesiDahilMi = vm.CumartesiDahilMi;
        b.ToplamIsGunu = IsGunuHesaplayici.IsGunuSay(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller);
        // Beyan yalnızca 4. sınıf öğrencisinde geçerlidir
        b.DevamZorunluDersYok = serbest;
        b.StajDonemiTipi = BasvuruKurallari.DonemTipiBelirle(b, donem, BasvuruKurallari.SerbestStaj(ogrenci, b));
        b.GuncellemeTarihi = DateTime.Now;

        var hatalar = await kurallar.KontrolEtAsync(b, ogrenci, firma, donem, ayar, gonderim: false);
        // Gönderilmiş başvuruda yalnızca henüz başlamamış bir staj için tarih seçilebilir
        if (gonderimSonrasi && b.BaslangicTarihi <= Bugun)
            hatalar.Add("Komisyona gönderilmiş başvuruda başlangıç tarihi bugünden sonra olmalıdır.");
        if (hatalar.Count > 0)
        {
            foreach (var h in hatalar) ModelState.AddModelError("", h);
            // Eklenmek üzere olan yeni firma/sorumlu kayıtları kaydedilmesin
            db.ChangeTracker.Clear();
            return await FormuTekrarGoster();
        }

        if (basvuru is null)
        {
            // İlan başvurusundan gelindiyse bağlantı kurulur: öğrenci ve firma, staj başvurusunun durumunu ilan sayfalarında görür.
            // Firma formda değiştirildiyse bağlantı kurulmaz.
            if (vm.IlanBasvuruID is int ibId && await db.IlanBasvurulari.AnyAsync(x => x.IlanBasvuruID == ibId && x.OgrenciID == OgrenciID
                    && x.Durum == IlanBasvuruDurumu.KabulEdildi && x.Ilan.FirmaID == firma.FirmaID))
                b.IlanBasvuruID = ibId;
            db.StajBasvurulari.Add(b);
        }

        if (yeniHesapAcildi)
            await bildirim.KomisyonaAsync("Yeni iş yeri sorumlusu kaydı",
                $"{User.AdSoyad()} başvurusunda {sorumlu!.Kullanici.AdSoyad} ({firma.FirmaAdi}) için hesap açıldı. Şifresini sıfırlayıp sorumluya iletiniz.",
                "/Admin/Sorumlular");

        if (eskiOzet is not null)
        {
            var yeniOzet = DuzenlemeOzeti(b, sorumlu?.Kullanici.AdSoyad);
            var degisiklikler = yeniOzet.Where(x => eskiOzet[x.Key] != x.Value)
                .Select(x => $"{x.Key}: {eskiOzet[x.Key]} → {x.Value}")
                .Concat(yuklenecekler.Select(y => $"{y.Tip.Ad} yeniden yüklendi"))
                .ToList();
            if (degisiklikler.Count == 0)
            {
                db.ChangeTracker.Clear();
                TempData["Basari"] = "Herhangi bir değişiklik yapılmadı.";
                return RedirectToAction(nameof(Detay), new { id = b.BasvuruID });
            }
            await DuzenlemeyiKaydetAsync(b, sorumlu, degisiklikler);
        }

        await db.SaveChangesAsync();

        // Evrak klasörü başvuru numarasıyla adlandırıldığı için dosyalar başvuru kaydedildikten sonra yazılır
        if (yuklenecekler.Count > 0)
        {
            foreach (var (tip, dosya) in yuklenecekler)
            {
                var (hata, kayit) = await dosyalar.KaydetAsync(dosya, $"basvurular/{b.BasvuruID}", ayar);
                if (hata is not null)
                {
                    TempData["Hata"] = $"Başvurunuz kaydedildi ancak {tip.Ad} yüklenemedi: {hata}";
                    return RedirectToAction(nameof(Detay), new { id = b.BasvuruID });
                }
                await EvrakEkleAsync(b.BasvuruID, tip, kayit!);
            }
            await db.SaveChangesAsync();
        }

        TempData["Basari"] = !gonderimSonrasi
            ? "Başvurunuz taslak olarak kaydedildi. Bilgileri ve evraklarınızı kontrol edip komisyona gönderiniz."
            : b.Durum == BasvuruDurumu.KomisyonOnayladi
                ? "Değişiklikleriniz kaydedildi; staj komisyonuna ve KPTO'ya bildirildi."
                : "Değişiklikleriniz kaydedildi ve staj komisyonuna bildirildi.";
        return RedirectToAction(nameof(Detay), new { id = b.BasvuruID });
    }

    // Düzenlemede karşılaştırılan bilgiler (dönem, aşama ve firma gönderimden sonra değişmez)
    private static Dictionary<string, string> DuzenlemeOzeti(StajBasvurusu b, string? sorumluAdi) => new()
    {
        ["Staj türü"] = b.StajTuru.GorunenAd(),
        ["Devam zorunlu ders beyanı"] = b.DevamZorunluDersYok ? "Alttan devam zorunlu dersi yok" : "—",
        ["Sigorta beyanı"] = b.SigortaBeyani?.GorunenAd() ?? "—",
        ["İş yeri sorumlusu"] = sorumluAdi ?? "—",
        ["Departman"] = b.Departman,
        ["Başlangıç tarihi"] = b.BaslangicTarihi.ToString("dd.MM.yyyy"),
        ["Bitiş tarihi"] = b.BitisTarihi.ToString("dd.MM.yyyy"),
        ["Cumartesi çalışma"] = b.CumartesiDahilMi ? "Evet" : "Hayır",
    };

    // Gönderimden sonraki düzenlemeyi kaydeder; komisyona, KPTO'ya gönderilmişse KPTO'ya ve iş yeri sorumlusuna bildirir
    private async Task DuzenlemeyiKaydetAsync(StajBasvurusu b, IsyeriSorumlusu? sorumlu, List<string> degisiklikler)
    {
        var metin = string.Join('\n', degisiklikler);
        db.BasvuruDuzenlemeleri.Add(new BasvuruDuzenlemesi
        {
            Basvuru = b, KullaniciID = User.KullaniciID(), Durum = b.Durum, Degisiklikler = metin[..Math.Min(2000, metin.Length)]
        });

        var ogrenci = await db.Ogrenciler.Where(o => o.OgrenciID == OgrenciID).Select(o => o.OgrenciNo).FirstAsync();
        var mesaj = $"{User.AdSoyad()} ({ogrenci}) – {b.StajAsamasi.GorunenAd()}, {b.Firma.FirmaAdi}: {string.Join("; ", degisiklikler)}";
        mesaj = mesaj[..Math.Min(1000, mesaj.Length)];
        await bildirim.KomisyonaAsync("Başvuru düzenlendi", mesaj, $"/Komisyon/Basvurular/Detay/{b.BasvuruID}");
        if (b.Durum == BasvuruDurumu.KomisyonOnayladi)
        {
            if (SgkKurallari.SgkGerekliMi(b))
                await bildirim.RoleAsync(Rol.Kpto, "KPTO'ya gönderilen başvuru düzenlendi",
                    mesaj + (b.SgkGirisTarihi is null ? "" : " (SGK girişi yapılmıştı; bildirgeyi kontrol ediniz.)"),
                    b.SgkGirisTarihi is null ? "/Kpto/Panel?sekme=giris" : "/Kpto/Panel?sekme=cikis");
            if (sorumlu is not null && sorumlu.SorumluID != 0)
                await bildirim.SorumluyaAsync(sorumlu.SorumluID, "Stajyerinizin staj bilgileri değişti", mesaj, "/Sorumlu/Stajyerler");
        }
    }

    // ---------------- Detay ----------------

    public async Task<IActionResult> Detay(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().Include(x => x.IsyeriAnketi).AsNoTracking().FirstOrDefaultAsync(x => x.BasvuruID == id);
        if (b is null || b.OgrenciID != OgrenciID) return NotFound();

        var ayar = await ayarServisi.GetirAsync();
        var tipler = await db.EvrakTipleri.AsNoTracking().OrderBy(t => t.Sira).ToListAsync();
        var tatiller = await ayarServisi.TatillerAsync();

        var vm = new BasvuruDetayViewModel
        {
            Basvuru = b,
            Ayar = ayar,
            YuklenebilirTipler = YuklenebilirTipler(b, tipler),
            DoldurulanGun = b.DefterGunleri.Count,
            OnaylananGun = b.DefterGunleri.Count(g => g.SorumluOnayi == GunOnayDurumu.Onaylandi),
            IptalEdilebilir = Durumlar.IptalEdilebilir.Contains(b.Durum),
            Form7Gerekli = b.Durum is BasvuruDurumu.KomisyonOnayladi or BasvuruDurumu.DevamEdiyor,
            GonderimSonrasiDuzenlenebilir = Durumlar.GonderimSonrasiDuzenlenebilir.Contains(b.Durum),
            AnketDoldurulabilir = AnketServisi.Doldurulabilir(b, Bugun),
            IzinEklenebilir = b.Durum == BasvuruDurumu.DevamEdiyor
        };

        if (Durumlar.Duzenlenebilir.Contains(b.Durum))
        {
            vm.GonderimEksikleri = BasvuruKurallari.EksikEvraklar(b, BasvuruKurallari.GonderimEvraklari(b), tipler)
                .Select(ad => $"{ad} yüklenmedi.").ToList();
            var ogrenci = await db.Ogrenciler.AsNoTracking().FirstAsync(o => o.OgrenciID == OgrenciID);
            vm.GonderimEksikleri.AddRange(await kurallar.KontrolEtAsync(b, ogrenci, b.Firma, b.Donem, ayar, gonderim: true));
        }

        if (b.Durum == BasvuruDurumu.KomisyonOnayladi)
            vm.BaslatmaEngeli = BaslatmaEngeli(b);
        vm.StajBaslatilabilir = b.Durum == BasvuruDurumu.KomisyonOnayladi && vm.BaslatmaEngeli is null;

        if (b.Durum is BasvuruDurumu.DevamEdiyor or BasvuruDurumu.DuzeltmeIstendi)
            vm.RaporEksikleri = BasvuruKurallari.RaporTeslimEksikleri(b, tatiller, Bugun);
        if (b.Durum is BasvuruDurumu.RaporTeslimEdildi or BasvuruDurumu.Degerlendirmede)
            vm.DefterGonderimTarihi = await db.IslemKayitlari.Where(k => k.BasvuruID == b.BasvuruID && k.Kaynak == "Ogrenci/Basvuru/RaporTeslim")
                .OrderByDescending(k => k.Tarih).Select(k => (DateTime?)k.Tarih).FirstOrDefaultAsync();

        return View(vm);
    }

    // ---------------- Evraklar ----------------

    [HttpPost]
    public async Task<IActionResult> EvrakYukle(int id, int evrakTipiId, IFormFile? dosya)
    {
        var b = await db.StajBasvurulari.Include(x => x.Evraklar).ThenInclude(e => e.EvrakTipi)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();

        var tipler = await db.EvrakTipleri.ToListAsync();
        var tip = YuklenebilirTipler(b, tipler).FirstOrDefault(t => t.EvrakTipiID == evrakTipiId);
        if (tip is null)
        {
            TempData["Hata"] = "Başvurunun bu aşamasında bu evrak yüklenemez.";
            return RedirectToAction(nameof(Detay), new { id, sekme = "evraklar" });
        }

        var ayar = await ayarServisi.GetirAsync();
        var (hata, kayit) = await dosyalar.KaydetAsync(dosya, $"basvurular/{id}", ayar);
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Detay), new { id });
        }

        await EvrakEkleAsync(id, tip, kayit!);
        b.GuncellemeTarihi = DateTime.Now;
        if (tip.Kod == EvrakKodlari.Dekont)
            await bildirim.RoleAsync(Rol.Kpto, "Yeni staj ücreti dekontu",
                $"{User.AdSoyad()} – {b.StajAsamasi.GorunenAd()} için dekont yükledi ({kayit!.DosyaAdi}).", "/Kpto/Panel/Dekontlar");
        await db.SaveChangesAsync();

        TempData["Basari"] = tip.Kod == EvrakKodlari.Dekont ? $"{tip.Ad} yüklendi ve KPTO'ya iletildi." : $"{tip.Ad} yüklendi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------------- Staj ücreti ----------------

    // Öğrenci iş yerinden staj ücreti alıp almadığını beyan eder. Alıyorsa dekont yüklemesi zorunlu olur ve KPTO bilgilendirilir.
    [HttpPost]
    public async Task<IActionResult> UcretBeyani(int id, bool aliyor)
    {
        var b = await db.StajBasvurulari.Include(x => x.Firma).Include(x => x.Evraklar).ThenInclude(e => e.EvrakTipi)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (!Durumlar.UcretBeyanEdilebilir.Contains(b.Durum))
        {
            TempData["Hata"] = "Staj ücreti beyanı bu aşamada değiştirilemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (!aliyor && b.Evraklar.Any(e => e.EvrakTipi.Kod == EvrakKodlari.Dekont && e.Durum != EvrakDurumu.Reddedildi))
        {
            TempData["Hata"] = "Yüklenmiş staj ücreti dekontunuz var; \"ücret almıyorum\" olarak değiştiremezsiniz. Yanlış yüklediyseniz önce dekontu siliniz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var degisti = b.UcretAliyorMu != aliyor;
        b.UcretAliyorMu = aliyor;
        b.UcretBeyanTarihi = DateTime.Now;
        if (degisti && aliyor)
        {
            var no = await db.Ogrenciler.Where(o => o.OgrenciID == OgrenciID).Select(o => o.OgrenciNo).FirstAsync();
            await bildirim.RoleAsync(Rol.Kpto, "Ücretli staj bildirimi",
                $"{User.AdSoyad()} ({no}) – {b.StajAsamasi.GorunenAd()}, {b.Firma.FirmaAdi}: iş yerinden staj ücreti aldığını bildirdi; dekontları yüklenecek.",
                "/Kpto/Panel/Dekontlar?sekme=bekleniyor");
        }
        await db.SaveChangesAsync();

        TempData["Basari"] = aliyor
            ? "Staj ücreti aldığınız kaydedildi ve KPTO'ya bildirildi. Her ödemenin banka dekontunu \"Staj Ücreti Dekontu\" olarak yükleyiniz."
            : "Staj ücreti almadığınız kaydedildi; dekont yüklemeniz gerekmez.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------------- Hastalık / mazeret izni ----------------

    // Öğrenci izin talebini gönderir; talep staj komisyonuna düşer. Komisyon izin sebebini geçerli bulursa
    // izinli günler stajın sonuna eklenir ve KPTO'ya iletilir (bkz. Komisyon/IzinlerController).
    [HttpPost]
    public async Task<IActionResult> IzinEkle(int id, IzinTuru tur, DateOnly? baslangic, int gun, string? aciklama, IFormFile? belge)
    {
        var b = await db.StajBasvurulari.Include(x => x.Firma).Include(x => x.Izinler).Include(x => x.DefterGunleri)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();

        var tatiller = await ayarServisi.TatillerAsync();
        var hata = IzinKurallari.Hata(b, baslangic, gun, aciklama, tatiller);
        var ayar = await ayarServisi.GetirAsync();
        KayitliDosya? kayit = null;
        if (hata is null && belge is { Length: > 0 })
            (hata, kayit) = await dosyalar.KaydetAsync(belge, $"basvurular/{id}", ayar);
        else if (hata is null && tur == IzinTuru.Hastalik)
            hata = "Hastalık izni için sağlık raporunu yükleyiniz.";
        if (hata is not null)
        {
            TempData["Hata"] = hata;
            return RedirectToAction(nameof(Detay), new { id });
        }

        // Talep önce komisyona gider: staj, defter ve SGK bitişi ancak komisyon onaylayınca değişir (Komisyon/Izinler)
        var izinBaslangic = baslangic!.Value;
        var izin = new StajIzni
        {
            Tur = tur, BaslangicTarihi = izinBaslangic, GunSayisi = gun, Aciklama = aciklama!.Trim()[..Math.Min(500, aciklama.Trim().Length)],
            EskiBitisTarihi = b.BitisTarihi, YeniBitisTarihi = IzinKurallari.YeniBitisTarihi(b, gun, tatiller),
            KaydedenKullaniciID = User.KullaniciID(), Durum = IzinDurumu.Bekliyor
        };
        b.Izinler.Add(izin);
        b.GuncellemeTarihi = DateTime.Now;
        if (kayit is not null)
            await EvrakEkleAsync(id, await db.EvrakTipleri.FirstAsync(t => t.Kod == EvrakKodlari.Izin), kayit);

        var ogrenci = await db.Ogrenciler.Where(o => o.OgrenciID == OgrenciID).Select(o => o.OgrenciNo).FirstAsync();
        await bildirim.KomisyonaAsync("Yeni izin talebi",
            $"{User.AdSoyad()} ({ogrenci}) – {b.StajAsamasi.GorunenAd()}, {b.Firma.FirmaAdi}: {tur.GorunenAd()}, "
            + $"{izinBaslangic:dd.MM.yyyy} itibarıyla {gun} iş günü. Gerekçe: {izin.Aciklama}",
            "/Komisyon/Izinler");
        await db.SaveChangesAsync();

        TempData["Basari"] = $"{gun} iş günlük izin talebiniz staj komisyonuna iletildi. Komisyon onaylarsa stajınız uzatılır "
                             + $"(tahmini yeni bitiş: {izin.YeniBitisTarihi:dd.MM.yyyy}); sonuç size bildirilecek.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> EvrakSil(int evrakId)
    {
        var evrak = await db.StajEvraklari.Include(e => e.Basvuru).Include(e => e.EvrakTipi)
            .FirstOrDefaultAsync(e => e.EvrakID == evrakId && e.Basvuru.OgrenciID == OgrenciID);
        if (evrak is null) return NotFound();

        var tipler = await db.EvrakTipleri.ToListAsync();
        if (evrak.Durum == EvrakDurumu.Onaylandi || YuklenebilirTipler(evrak.Basvuru, tipler).All(t => t.EvrakTipiID != evrak.EvrakTipiID))
        {
            TempData["Hata"] = "Bu evrak silinemez.";
            return RedirectToAction(nameof(Detay), new { id = evrak.BasvuruID });
        }

        dosyalar.Sil(evrak.DosyaYolu);
        db.StajEvraklari.Remove(evrak);
        await db.SaveChangesAsync();
        TempData["Basari"] = $"{evrak.EvrakTipi.Ad} silindi.";
        return RedirectToAction(nameof(Detay), new { id = evrak.BasvuruID });
    }

    // ---------------- Durum işlemleri ----------------

    // Taslak / evrak eksik başvuruyu komisyona gönderir
    [HttpPost]
    public async Task<IActionResult> Gonder(int id)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (!Durumlar.Duzenlenebilir.Contains(b.Durum)) return RedirectToAction(nameof(Detay), new { id });

        var ayar = await ayarServisi.GetirAsync();
        var tipler = await db.EvrakTipleri.ToListAsync();
        var hatalar = BasvuruKurallari.EksikEvraklar(b, BasvuruKurallari.GonderimEvraklari(b), tipler)
            .Select(ad => $"{ad} yüklenmedi.").ToList();
        if (b.SigortaBeyani is null)
            hatalar.Add("Öğrenci Beyan ve Taahhütnamesi'nde sigorta durumunuzu seçmediniz. Başvuruyu düzenleyip seçiniz.");
        hatalar.AddRange(await kurallar.KontrolEtAsync(b, b.Ogrenci, b.Firma, b.Donem, ayar, gonderim: true));

        if (hatalar.Count > 0)
        {
            TempData["Hatalar"] = string.Join('\n', hatalar);
            return RedirectToAction(nameof(Detay), new { id });
        }

        var tekrar = b.Durum == BasvuruDurumu.EvrakEksik;
        b.Durum = BasvuruDurumu.Gonderildi;
        b.GonderimTarihi = DateTime.Now;
        b.GuncellemeTarihi = DateTime.Now;
        await bildirim.KomisyonaAsync(tekrar ? "Eksik evrakı tamamlanan başvuru" : "Yeni staj başvurusu",
            $"{b.Ogrenci.Kullanici.AdSoyad} – {b.StajAsamasi.GorunenAd()}, {b.Firma.FirmaAdi}",
            $"/Komisyon/Basvurular/Detay/{id}");
        // İlanından kabul ettiği öğrencinin okula başvurduğunu firma da bilsin
        if (!tekrar && b.IlanBasvuruID is int ibId)
        {
            var ilanId = await db.IlanBasvurulari.Where(x => x.IlanBasvuruID == ibId).Select(x => x.IlanID).FirstAsync();
            await bildirim.SorumluyaAsync(b.SorumluID, "Kabul ettiğiniz öğrenci okula başvurdu",
                $"{b.Ogrenci.Kullanici.AdSoyad} staj başvurusunu ({b.StajAsamasi.GorunenAd()}, {b.BaslangicTarihi:dd.MM.yyyy} – {b.BitisTarihi:dd.MM.yyyy}) staj komisyonuna gönderdi. Komisyon onayından sonra Stajyerlerim listenize eklenecek.",
                $"/Sorumlu/Ilanlar/Basvuranlar/{ilanId}");
        }
        await db.SaveChangesAsync();

        TempData["Basari"] = "Başvurunuz staj komisyonuna gönderildi. Sonucu bu sayfadan ve bildirimlerden takip edebilirsiniz.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> Sil(int id)
    {
        var b = await db.StajBasvurulari.Include(x => x.Evraklar)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (b.Durum != BasvuruDurumu.Taslak)
        {
            TempData["Hata"] = "Yalnızca taslak başvurular silinebilir.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        foreach (var e in b.Evraklar) dosyalar.Sil(e.DosyaYolu);
        db.StajBasvurulari.Remove(b);
        await db.SaveChangesAsync();
        TempData["Basari"] = "Taslak başvuru silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Komisyon onayından sonra, SGK işe giriş bildirgesi yüklenince staj başlar
    [HttpPost]
    public async Task<IActionResult> Baslat(int id)
    {
        var b = await db.StajBasvurulari.Include(x => x.Firma).Include(x => x.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(x => x.Evraklar).ThenInclude(e => e.EvrakTipi)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();

        var engel = b.Durum == BasvuruDurumu.KomisyonOnayladi ? BaslatmaEngeli(b) : "Staj bu durumda başlatılamaz.";
        if (engel is not null)
        {
            TempData["Hata"] = engel;
            return RedirectToAction(nameof(Detay), new { id });
        }

        b.Durum = BasvuruDurumu.DevamEdiyor;
        b.GuncellemeTarihi = DateTime.Now;
        await bildirim.SorumluyaAsync(b.SorumluID, "Stajyeriniz staja başladı",
            $"{b.Ogrenci.Kullanici.AdSoyad} stajına başladı. Staj defteri günlerini panelinizden onaylayabilirsiniz.", "/Sorumlu/Defter");
        await db.SaveChangesAsync();

        TempData["Basari"] = "Stajınız başladı. Staj defterinizi her gün doldurmayı unutmayınız.";
        return RedirectToAction("Index", "Defter", new { basvuruId = id });
    }

    // Staj defterinin komisyona gönderilmesi. Öğrenci göndermeden önce defterin ön izlemesini inceleyip onaylamalıdır.
    [HttpPost]
    public async Task<IActionResult> RaporTeslim(int id, bool onizlemeOnayi = false)
    {
        var b = await db.StajBasvurulari.DetayliBasvuru().FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (b.Durum is not (BasvuruDurumu.DevamEdiyor or BasvuruDurumu.DuzeltmeIstendi))
            return RedirectToAction(nameof(Detay), new { id });

        var eksikler = BasvuruKurallari.RaporTeslimEksikleri(b, await ayarServisi.TatillerAsync(), Bugun);
        if (eksikler.Count > 0)
        {
            TempData["Hatalar"] = string.Join('\n', eksikler);
            return RedirectToAction(nameof(Detay), new { id });
        }
        if (!onizlemeOnayi)
        {
            TempData["Hata"] = "Staj defterini göndermeden önce ön izlemesini inceleyip onay kutusunu işaretleyiniz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        b.Durum = BasvuruDurumu.RaporTeslimEdildi;
        b.GuncellemeTarihi = DateTime.Now;
        await bildirim.KomisyonaAsync("Staj defteri gönderildi",
            $"{b.Ogrenci.Kullanici.AdSoyad} – {b.StajAsamasi.GorunenAd()} staj defterini komisyona gönderdi.",
            $"/Komisyon/Degerlendirme/Detay/{id}");
        await db.SaveChangesAsync();

        TempData["Basari"] = "Staj defteriniz komisyona gönderildi. Komisyon değerlendirmesini ve olası mülakat tarihini bildirimlerden takip ediniz. Bu sayfadaki kısa iş yeri anketini de doldurabilirsiniz.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // Öğrencinin iş yerini puanladığı anket. İş yeri sorumlusuna bildirim gitmez ve sonuçlar ona gösterilmez.
    [HttpPost]
    public async Task<IActionResult> Anket(int id, AnketFormViewModel vm)
    {
        var b = await db.StajBasvurulari.Include(x => x.IsyeriAnketi).FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (!AnketServisi.Doldurulabilir(b, Bugun))
            TempData["Hata"] = "İş yeri anketi staj bittikten sonra doldurulur.";
        else if (!ModelState.IsValid)
            TempData["Hata"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).Distinct());
        else
        {
            var a = b.IsyeriAnketi ??= new IsyeriAnketi();
            a.Ilgi = vm.Ilgi;
            a.Ogrenme = vm.Ogrenme;
            a.Ortam = vm.Ortam;
            a.Tavsiye = vm.Tavsiye;
            a.Gorus = string.IsNullOrWhiteSpace(vm.Gorus) ? null : vm.Gorus.Trim();
            a.Tarih = DateTime.Now;
            await db.SaveChangesAsync();
            TempData["Basari"] = "İş yeri değerlendirmeniz kaydedildi. Teşekkür ederiz.";
        }
        return RedirectToAction(nameof(Detay), new { id });
    }

    // Bölüm Esasları 4-e / Rehber 3: stajdan vazgeçen öğrenci 1 hafta içinde Form 7 ile bildirir
    [HttpPost]
    public async Task<IActionResult> Iptal(int id, string? neden)
    {
        var b = await db.StajBasvurulari.Include(x => x.Ogrenci).ThenInclude(o => o.Kullanici).Include(x => x.Firma)
            .Include(x => x.Evraklar).ThenInclude(e => e.EvrakTipi)
            .FirstOrDefaultAsync(x => x.BasvuruID == id && x.OgrenciID == OgrenciID);
        if (b is null) return NotFound();
        if (!Durumlar.IptalEdilebilir.Contains(b.Durum)) return RedirectToAction(nameof(Detay), new { id });

        if (string.IsNullOrWhiteSpace(neden))
        {
            TempData["Hata"] = "İptal nedenini yazınız.";
            return RedirectToAction(nameof(Detay), new { id });
        }
        var form7Gerekli = b.Durum is BasvuruDurumu.KomisyonOnayladi or BasvuruDurumu.DevamEdiyor;
        if (form7Gerekli && !b.Evraklar.Any(e => e.EvrakTipi.Kod == EvrakKodlari.Form7))
        {
            TempData["Hata"] = "Onaylanmış bir stajı iptal etmek için önce Form 7 - Staj İptal Formu'nu yüklemelisiniz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var ayar = await ayarServisi.GetirAsync();
        var gecikme = Bugun > b.BaslangicTarihi.AddDays(ayar.IptalSuresiGun);

        b.Durum = BasvuruDurumu.IptalEdildi;
        b.IptalNedeni = neden.Trim();
        b.IptalTarihi = DateTime.Now;
        b.GuncellemeTarihi = DateTime.Now;

        var mesaj = $"{b.Ogrenci.Kullanici.AdSoyad} – {b.StajAsamasi.GorunenAd()} stajını iptal etti. Neden: {b.IptalNedeni}"
                    + (gecikme ? $" (Uyarı: iptal bildirimi {ayar.IptalSuresiGun} günlük süreden sonra yapıldı.)" : "");
        await bildirim.KomisyonaAsync("Staj iptali", mesaj, $"/Admin/Basvurular/Detay/{id}");
        // SGK girişi yapılmışsa KPTO işten ayrılış bildirgesini vermelidir
        if (b.SgkGirisTarihi is not null)
            await bildirim.RoleAsync(Rol.Kpto, "SGK çıkışı yapılacak (staj iptal edildi)",
                $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) stajını iptal etti. SGK işten ayrılış bildirgesini veriniz.", "/Kpto/Panel?sekme=cikis");
        else if (form7Gerekli && !b.Firma.YurtDisiMi)
            await bildirim.RoleAsync(Rol.Kpto, "Staj iptal edildi (SGK girişi yapmayınız)",
                $"{b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo}) stajını başlamadan iptal etti; SGK işe giriş bildirgesi verilmeyecek.", "/Kpto/Panel");
        if (form7Gerekli)
            await bildirim.SorumluyaAsync(b.SorumluID, "Staj iptal edildi", mesaj);
        await db.SaveChangesAsync();

        TempData["Basari"] = "Staj başvurunuz iptal edildi.";
        return RedirectToAction(nameof(Detay), new { id });
    }

    // ---------------- Yardımcı (AJAX) ----------------

    // Form ekranında başlangıç tarihine göre bitiş tarihini / iş günü sayısını hesaplar.
    // enAzBitis - enCokBitis: en az (20) ve en fazla (30) iş gününe göre takvimde seçilebilecek bitiş aralığı
    [HttpGet]
    public async Task<IActionResult> IsGunu(DateOnly baslangic, DateOnly? bitis, bool cumartesi, int? gun)
    {
        var tatiller = await ayarServisi.TatillerAsync();
        var enAzGun = Math.Clamp(gun ?? 20, 1, 200);
        var enCokGun = Math.Clamp((await ayarServisi.GetirAsync()).StajMaxGun, enAzGun, 200);
        var enAzBitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, enAzGun, cumartesi, tatiller);
        var enCokBitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, enCokGun, cumartesi, tatiller);
        var son = bitis ?? enAzBitis;

        var aradakiTatiller = tatiller.Where(t => t >= baslangic && t <= son).Order().Select(t => t.ToString("dd.MM.yyyy")).ToList();
        return Json(new
        {
            bitis = son.ToString("yyyy-MM-dd"),
            isGunu = IsGunuHesaplayici.IsGunuSay(baslangic, son, cumartesi, tatiller),
            enAzBitis = enAzBitis.ToString("yyyy-MM-dd"),
            enCokBitis = enCokBitis.ToString("yyyy-MM-dd"),
            tatiller = aradakiTatiller
        });
    }

    // ---------------- Yardımcı metotlar ----------------

    private Task<StajBasvurusu?> KendiBasvurusuAsync(int id) =>
        db.StajBasvurulari.FirstOrDefaultAsync(b => b.BasvuruID == id && b.OgrenciID == OgrenciID);

    // Yüklenen evrakı başvuruya ekler; aynı türden önceki (onaylanmamış) evrak yenisiyle değiştirilir.
    // Dekont ve izin belgesi gibi her seferinde ayrı yüklenen evraklar birbirinin yerine geçmez.
    private async Task EvrakEkleAsync(int basvuruId, EvrakTipi tip, KayitliDosya kayit)
    {
        List<StajEvraki> eskiler = EvrakKodlari.Coklu.Contains(tip.Kod) ? [] : await db.StajEvraklari
            .Where(e => e.BasvuruID == basvuruId && e.EvrakTipiID == tip.EvrakTipiID && e.Durum != EvrakDurumu.Onaylandi)
            .ToListAsync();
        foreach (var eski in eskiler)
        {
            dosyalar.Sil(eski.DosyaYolu);
            db.StajEvraklari.Remove(eski);
        }

        db.StajEvraklari.Add(new StajEvraki
        {
            BasvuruID = basvuruId, EvrakTipiID = tip.EvrakTipiID, DosyaAdi = kayit.DosyaAdi, DosyaYolu = kayit.DosyaYolu,
            DosyaBoyutu = kayit.Boyut, IcerikTipi = kayit.IcerikTipi, YukleyenKullaniciID = User.KullaniciID()
        });
    }

    // Başvurunun durumuna göre öğrencinin yükleyebileceği evrak türleri
    private static List<EvrakTipi> YuklenebilirTipler(StajBasvurusu b, List<EvrakTipi> tipler)
    {
        string[] kodlar = b.Durum switch
        {
            BasvuruDurumu.Taslak or BasvuruDurumu.EvrakEksik =>
                [EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Form6, EvrakKodlari.Transkript],
            BasvuruDurumu.Gonderildi => [EvrakKodlari.Form7],
            BasvuruDurumu.KomisyonOnayladi => [EvrakKodlari.Sgk, EvrakKodlari.Form6, EvrakKodlari.Form7],
            BasvuruDurumu.DevamEdiyor => [EvrakKodlari.Sgk, EvrakKodlari.Rapor, EvrakKodlari.Form7],
            BasvuruDurumu.DuzeltmeIstendi => [EvrakKodlari.Rapor],
            _ => []
        };
        // Dekont yalnızca staj ücreti aldığını beyan eden öğrenciden istenir
        if (b.UcretAliyorMu == true && Durumlar.DekontYuklenebilir.Contains(b.Durum)) kodlar = [.. kodlar, EvrakKodlari.Dekont];
        return tipler.Where(t => kodlar.Contains(t.Kod)).OrderBy(t => t.Sira).ToList();
    }

    private static string? BaslatmaEngeli(StajBasvurusu b)
    {
        if (Bugun < b.BaslangicTarihi)
            return $"Staj {b.BaslangicTarihi:dd.MM.yyyy} tarihinde başlayacak. O gün stajı başlatabilirsiniz.";
        // SGK girişi KPTO tarafından sisteme işlendiyse öğrencinin ayrıca belge yüklemesi gerekmez
        if (SgkKurallari.SgkGerekliMi(b) && b.SgkGirisTarihi is null && !b.Evraklar.Any(e => e.EvrakTipi.Kod == EvrakKodlari.Sgk))
            return "SGK işe giriş bildiriminiz henüz KPTO tarafından sisteme işlenmedi. Girişiniz yapıldığında bildirim alacaksınız; isterseniz e-Devlet'ten aldığınız SGK işe giriş belgesini kendiniz de yükleyebilirsiniz.";
        return null;
    }

    private async Task ListeleriDoldurAsync(BasvuruFormViewModel vm, StajAyarlari ayar)
    {
        vm.Staj1Gun = ayar.Staj1Gun;
        vm.Staj2Gun = ayar.Staj2Gun;
        vm.StajMaxGun = ayar.StajMaxGun;

        var bugun = Bugun;
        var donemler = await db.AkademikDonemler.Where(d => d.AktifMi).OrderBy(d => d.BaslangicTarihi).AsNoTracking().ToListAsync();
        vm.Donemler = donemler.Select(d => new SelectListItem(
            $"{d.AkademikYil} {d.DonemTipi.GorunenAd()} (staj: {d.BaslangicTarihi:dd.MM.yyyy} – {d.BitisTarihi:dd.MM.yyyy}, son başvuru: {d.BasvuruSonTarihi:dd.MM.yyyy})",
            d.DonemID.ToString())).ToList();
        var tatiller = await ayarServisi.TatillerAsync();
        var enAzGun = Math.Min(ayar.Staj1Gun, ayar.Staj2Gun);
        string EnGec(AkademikDonem d, bool cumartesi) =>
            IsGunuHesaplayici.SonBaslangicHesapla(d.BitisTarihi, enAzGun, cumartesi, tatiller).ToString("yyyy-MM-dd");
        vm.DonemlerJson = JsonSerializer.Serialize(donemler.Select(d => new
        {
            id = d.DonemID, baslangic = d.BaslangicTarihi.ToString("yyyy-MM-dd"), bitis = d.BitisTarihi.ToString("yyyy-MM-dd"),
            dersDonemi = d.DonemTipi != DonemTipi.Yaz,
            enErken = BasvuruKurallari.EnErkenBaslangic(d, ayar, bugun).ToString("yyyy-MM-dd"),
            // Stajın dönem bitmeden sığacağı en geç başlangıç
            enGec = EnGec(d, false), enGecCumartesi = EnGec(d, true),
            basvuruSon = d.BasvuruSonTarihi.ToString("yyyy-MM-dd"),
            evrakSon = d.EvrakSonTarihi.ToString("yyyy-MM-dd"),
            raporSon = d.RaporSonTarihi.ToString("yyyy-MM-dd")
        }));
        vm.MinBasvuruOnceHafta = ayar.MinBasvuruOnceHafta;
        vm.SerbestStajHakki = BasvuruKurallari.SerbestStajHakki(await db.Ogrenciler.AsNoTracking().FirstAsync(o => o.OgrenciID == OgrenciID));
        vm.SerbestEnErken = bugun.AddDays(7 * ayar.MinBasvuruOnceHafta).ToString("yyyy-MM-dd");

        vm.DoluAsamalar = await db.StajBasvurulari
            .Where(b => b.OgrenciID == OgrenciID && b.BasvuruID != vm.BasvuruID && !Durumlar.Pasif.Contains(b.Durum))
            .Select(b => b.StajAsamasi).ToListAsync();

        // Komisyonun uygun bulmadığı firmalar listelenmez
        var firmalar = await db.Firmalar.Where(f => f.OnayDurumu != FirmaOnayDurumu.UygunDegil)
            .OrderBy(f => f.FirmaAdi).AsNoTracking().ToListAsync();

        // Daha önce öğrencilerin staj yaptığı yerler, stajyer sayısıyla birlikte öne çıkarılır
        var gecmisStajlar = await db.StajBasvurulari.Where(b => IstatistikServisi.StajaBaslamis.Contains(b.Durum))
            .Select(b => new { b.FirmaID, b.Departman }).AsNoTracking().ToListAsync();
        var stajSayilari = gecmisStajlar.GroupBy(s => s.FirmaID).ToDictionary(g => g.Key, g => g.ToList());
        vm.GecmisStajYerleri = firmalar.Where(f => stajSayilari.ContainsKey(f.FirmaID))
            .Select(f => new GecmisStajYeri(f.FirmaID, f.FirmaAdi, f.Sehir, f.FaaliyetAlani, stajSayilari[f.FirmaID].Count,
                stajSayilari[f.FirmaID].Select(s => s.Departman).Distinct(StringComparer.CurrentCultureIgnoreCase).OrderBy(d => d).ToList()))
            .OrderByDescending(f => f.StajyerSayisi).ThenBy(f => f.FirmaAdi)
            .ToList();

        // Öğrenci görüşleri: yalnızca Kurum Havuzu'nda sayfası olan (uygun) kurumlar için bağlantı verilir
        var puanlar = await anketServisi.PuanlarAsync();
        vm.PuanlarJson = JsonSerializer.Serialize(firmalar.Where(f => f.OnayDurumu == FirmaOnayDurumu.Uygun && puanlar.ContainsKey(f.FirmaID))
            .ToDictionary(f => f.FirmaID, f => new { ortalama = puanlar[f.FirmaID].Ortalama.ToString("0.0"), sayi = puanlar[f.FirmaID].Sayi }));

        var gecmisGrup = new SelectListGroup { Name = "Daha önce staj yapılan yerler" };
        var digerGrup = new SelectListGroup { Name = "Diğer kayıtlı kurumlar" };
        vm.Firmalar = firmalar
            .OrderBy(f => stajSayilari.ContainsKey(f.FirmaID) ? 0 : 1)
            .Select(f => new SelectListItem(
                f.FirmaAdi + $" – {f.Sehir}"
                + (stajSayilari.TryGetValue(f.FirmaID, out var s) ? $" ({s.Count} stajyer)" : "")
                + (f.OnayDurumu == FirmaOnayDurumu.Beklemede ? " (komisyon incelemesinde)" : ""),
                f.FirmaID.ToString())
            { Group = stajSayilari.ContainsKey(f.FirmaID) ? gecmisGrup : digerGrup })
            .ToList();

        var sorumlular = await db.IsyeriSorumlulari.Where(s => s.Kullanici.AktifMi)
            .Select(s => new { id = s.SorumluID, firmaId = s.FirmaID, ad = s.Kullanici.Ad + " " + s.Kullanici.Soyad, unvan = s.Unvan, bolum = s.MezuniyetBolumu, s.MezunUniversite })
            .AsNoTracking().ToListAsync();
        vm.SorumlularJson = JsonSerializer.Serialize(sorumlular.Select(s => new
        {
            s.id, s.firmaId,
            ad = s.ad + (string.IsNullOrEmpty(s.unvan) ? "" : $" – {s.unvan}")
                 + $" ({s.bolum.GorunenAd()}{(string.IsNullOrEmpty(s.MezunUniversite) ? "" : $", {s.MezunUniversite}")})"
        }));

        if (vm.BasvuruID is int basvuruId)
        {
            var evraklar = await db.StajEvraklari
                .Where(e => e.BasvuruID == basvuruId && e.Durum != EvrakDurumu.Reddedildi
                            && (e.EvrakTipi.Kod == EvrakKodlari.Form2 || e.EvrakTipi.Kod == EvrakKodlari.Spas || e.EvrakTipi.Kod == EvrakKodlari.Transkript))
                .OrderByDescending(e => e.YuklenmeTarihi)
                .Select(e => new { e.EvrakTipi.Kod, e.DosyaAdi }).AsNoTracking().ToListAsync();
            vm.MevcutForm2 = evraklar.FirstOrDefault(e => e.Kod == EvrakKodlari.Form2)?.DosyaAdi;
            vm.MevcutSpas = evraklar.FirstOrDefault(e => e.Kod == EvrakKodlari.Spas)?.DosyaAdi;
            vm.MevcutTranskript = evraklar.FirstOrDefault(e => e.Kod == EvrakKodlari.Transkript)?.DosyaAdi;
        }
    }
}
