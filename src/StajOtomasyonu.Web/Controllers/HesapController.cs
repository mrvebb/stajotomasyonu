using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Controllers;

public class HesapController(
    StajDbContext db,
    IPasswordHasher<Kullanici> hasher,
    AyarServisi ayarServisi,
    EpostaServisi eposta,
    EpostaDogrulama dogrulama,
    BildirimServisi bildirim,
    SsoAyarlari sso,
    GirisKilidi girisKilidi,
    IConfiguration config,
    IslemGunlugu islemGunlugu,
    ILogger<HesapController> log) : Controller
{
    // Kayıt ve kod gönderimi gibi e-posta gönderen istekler için IP başına sınır (Program.cs)
    public const string HizSiniriPolitikasi = "eposta";

    // ---------------- Giriş / Çıkış ----------------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Giris(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return PanelineYonlendir(User.Rol());

        return View(new GirisViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> Giris(GirisViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var email = model.Email.Trim().ToLowerInvariant();

        // Çok sayıda hatalı denemeden sonra hesap bir süre kilitlenir (şifre deneme saldırılarına karşı)
        if (girisKilidi.KalanKilit(email, DateTime.Now) is TimeSpan kalan)
        {
            await islemGunlugu.GirisAsync(HttpContext, null, email, basarili: false, "hesap kilitli");
            ModelState.AddModelError("", KilitMesaji(kalan));
            return View(model);
        }

        var kullanici = await KullaniciGetirAsync(k => k.Email == email);

        // Kullanıcı yok / şifre yanlış ayrımı yapılmaz (hesap tahmini önlenir)
        if (kullanici is null
            || hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, model.Sifre) == PasswordVerificationResult.Failed)
        {
            var kilitlendi = girisKilidi.HataliDeneme(email, DateTime.Now);
            await islemGunlugu.GirisAsync(HttpContext, kullanici, email, basarili: false,
                kullanici is null ? "kayıtlı olmayan e-posta" : kilitlendi ? "şifre hatalı, hesap geçici olarak kilitlendi" : "şifre hatalı");
            if (kilitlendi)
            {
                log.LogWarning("Çok sayıda hatalı giriş denemesi, hesap geçici olarak kilitlendi: {Email}", email);
                ModelState.AddModelError("", KilitMesaji(GirisKilidi.KilitSuresi));
            }
            else
            {
                var hak = girisKilidi.KalanHak(email, DateTime.Now);
                ModelState.AddModelError("", hak <= 2
                    ? $"E-posta veya şifre hatalı. {hak} hatalı deneme daha yaparsanız hesap {(int)GirisKilidi.KilitSuresi.TotalMinutes} dakika kilitlenecek."
                    : "E-posta veya şifre hatalı.");
            }
            return View(model);
        }

        girisKilidi.Temizle(email);

        if (!kullanici.AktifMi)
        {
            await islemGunlugu.GirisAsync(HttpContext, kullanici, email, basarili: false, "hesap pasif");
            ModelState.AddModelError("", "Hesabınız pasif durumdadır. Staj komisyonu ile iletişime geçiniz.");
            return View(model);
        }

        // Kendi kaydını açan öğrenci, e-postasını doğrulayana kadar giriş yapamaz
        if (!kullanici.EpostaDogrulandiMi)
        {
            var kodGecerli = kullanici.DogrulamaKoduSonGecerlilik > DateTime.Now && kullanici.DogrulamaDenemeSayisi < EpostaDogrulama.MaxDeneme;
            if (!kodGecerli && EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now) == 0)
                await KodGonderAsync(kullanici);
            TempData["Bilgi"] = "E-posta adresiniz henüz doğrulanmadı. Lütfen e-postanıza gönderilen 6 haneli kodu giriniz.";
            return RedirectToAction(nameof(EpostaDogrula), new { email = kullanici.Email });
        }

        await OturumAcAsync(kullanici, model.BeniHatirla);
        kullanici.SonGirisTarihi = DateTime.Now;
        await db.SaveChangesAsync();

        if (kullanici.SifreDegistirmeliMi)
        {
            TempData["Hata"] = "Hesabınız geçici bir şifre ile açıldı. Devam etmeden önce lütfen yeni bir şifre belirleyiniz.";
            return RedirectToAction(nameof(Profil));
        }

        if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return LocalRedirect(model.ReturnUrl);

        return PanelineYonlendir(kullanici.Rol);
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Cikis()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }

    [AllowAnonymous]
    public IActionResult ErisimEngellendi() => View();

    // ---------------- Öğrenci kaydı ve e-posta doğrulama ----------------

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Kayit()
    {
        if (User.Identity?.IsAuthenticated == true)
            return PanelineYonlendir(User.Rol());

        ViewBag.BolumKodu = (await ayarServisi.GetirAsync()).BolumKodu;
        return View(new OgrenciKayitViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(HizSiniriPolitikasi)]
    public async Task<IActionResult> Kayit(OgrenciKayitViewModel vm)
    {
        var bolumKodu = (await ayarServisi.GetirAsync()).BolumKodu;
        ViewBag.BolumKodu = bolumKodu;

        var no = vm.OgrenciNo?.Trim() ?? "";
        var tckn = vm.TCKN?.Trim() ?? "";
        var email = Dogrulama.OgrenciEpostasi(no);

        if (Dogrulama.OgrenciNoHatasi(no, bolumKodu) is string noHatasi)
            ModelState.AddModelError(nameof(vm.OgrenciNo), noHatasi);
        if (!Dogrulama.TcknGecerliMi(tckn))
            ModelState.AddModelError(nameof(vm.TCKN), "Geçerli bir T.C. Kimlik No giriniz.");
        if (ModelState.GetFieldValidationState(nameof(vm.Sifre)) != ModelValidationState.Invalid
            && Dogrulama.SifreHatasi(vm.Sifre) is string sifreHatasi)
            ModelState.AddModelError(nameof(vm.Sifre), sifreHatasi);

        // Daha önce başlatılıp doğrulanmamış bir kayıt varsa üzerine yazılır; böylece yanlış girilen bilgi düzeltilebilir.
        // Doğrulanmış bir hesabın bilgileri bu formla değiştirilemez.
        var mevcut = await db.Kullanicilar.Include(k => k.Ogrenci).FirstOrDefaultAsync(k => k.Email == email);
        if (mevcut is not null && (mevcut.EpostaDogrulandiMi || mevcut.Rol != Rol.Ogrenci))
        {
            ModelState.AddModelError(nameof(vm.OgrenciNo), "Bu öğrenci numarasıyla açılmış bir hesap zaten var. Giriş sayfasını kullanınız; şifrenizi unuttuysanız staj komisyonuna başvurunuz.");
            mevcut = null;
        }
        else
        {
            var mevcutId = mevcut?.KullaniciID ?? 0;
            if (await db.Ogrenciler.AnyAsync(o => o.OgrenciNo == no && o.KullaniciID != mevcutId))
                ModelState.AddModelError(nameof(vm.OgrenciNo), "Bu öğrenci numarası başka bir hesapta kayıtlı. Staj komisyonuna başvurunuz.");
            if (await db.Ogrenciler.AnyAsync(o => o.TCKN == tckn && o.KullaniciID != mevcutId))
                ModelState.AddModelError(nameof(vm.TCKN), "Bu T.C. Kimlik No ile kayıtlı başka bir hesap var. Staj komisyonuna başvurunuz.");
        }

        if (!ModelState.IsValid)
            return View(vm);

        var kullanici = mevcut ?? new Kullanici { Email = email, Rol = Rol.Ogrenci };
        kullanici.Ad = Dogrulama.AdDuzelt(vm.Ad);
        kullanici.Soyad = Dogrulama.AdDuzelt(vm.Soyad);
        kullanici.Telefon = string.IsNullOrWhiteSpace(vm.Telefon) ? null : vm.Telefon.Trim();
        kullanici.AktifMi = true;
        kullanici.EpostaDogrulandiMi = false;
        kullanici.SifreHash = hasher.HashPassword(kullanici, vm.Sifre);

        var ogrenci = mevcut?.Ogrenci ?? new Ogrenci { Kullanici = kullanici };
        ogrenci.OgrenciNo = no;
        ogrenci.TCKN = tckn;
        ogrenci.Sinif = vm.Sinif;
        ogrenci.TamamlananYariyil = Ogrenci.SiniftanYariyil(vm.Sinif);
        if (mevcut is null)
            db.Ogrenciler.Add(ogrenci);
        await db.SaveChangesAsync();

        if (EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now) == 0)
            await KodGonderAsync(kullanici);
        else
            TempData["Bilgi"] = "Bilgileriniz güncellendi. Az önce gönderilen kodu kullanabilirsiniz.";

        return RedirectToAction(nameof(EpostaDogrula), new { email });
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> EpostaDogrula(string? email)
    {
        var kullanici = await DogrulanmamisKullaniciAsync(email);
        if (kullanici is null)
            return RedirectToAction(nameof(Giris));

        ViewBag.Bekleme = EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now);
        return View(new EpostaDogrulaViewModel { Email = kullanici.Email });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> EpostaDogrula(EpostaDogrulaViewModel vm)
    {
        var kullanici = await DogrulanmamisKullaniciAsync(vm.Email);
        if (kullanici is null)
            return RedirectToAction(nameof(Giris));

        if (ModelState.IsValid)
        {
            var sonuc = dogrulama.Dogrula(kullanici, vm.Kod, DateTime.Now);
            if (sonuc == KodSonucu.Basarili)
            {
                await bildirim.KomisyonaAsync("Yeni öğrenci kaydı",
                    $"{kullanici.AdSoyad} ({kullanici.Ogrenci!.OgrenciNo}) kendi hesabını açtı ve e-postasını doğruladı ({kullanici.Ogrenci.Sinif}. sınıf). Tamamlanan yarıyıl sınıftan hesaplandı ({kullanici.Ogrenci.TamamlananYariyil}); farklıysa öğrenci kartından düzeltiniz.",
                    $"/Admin/Ogrenciler/Detay/{kullanici.Ogrenci.OgrenciID}");
                kullanici.SonGirisTarihi = DateTime.Now;
                await db.SaveChangesAsync();
                await OturumAcAsync(kullanici, kalici: false);
                TempData["Basari"] = "E-posta adresiniz doğrulandı ve hesabınız açıldı. Staj Otomasyonuna hoş geldiniz!";
                return PanelineYonlendir(Rol.Ogrenci);
            }

            await db.SaveChangesAsync(); // hatalı deneme sayısı
            ModelState.AddModelError(nameof(vm.Kod), sonuc switch
            {
                KodSonucu.Hatali => $"Kod hatalı. Kalan deneme hakkınız: {EpostaDogrulama.MaxDeneme - kullanici.DogrulamaDenemeSayisi}.",
                KodSonucu.SuresiDoldu => "Kodun süresi doldu. Aşağıdan yeni kod isteyiniz.",
                KodSonucu.DenemeHakkiBitti => "Çok sayıda hatalı deneme yapıldı. Güvenliğiniz için bu kod iptal edildi; yeni kod isteyiniz.",
                _ => "Geçerli bir kodunuz yok. Aşağıdan yeni kod isteyiniz."
            });
        }

        ViewBag.Bekleme = EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now);
        return View(vm);
    }

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(HizSiniriPolitikasi)]
    public async Task<IActionResult> KoduTekrarGonder(string? email)
    {
        var kullanici = await DogrulanmamisKullaniciAsync(email);
        if (kullanici is null)
            return RedirectToAction(nameof(Giris));

        var bekleme = EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now);
        if (bekleme > 0)
            TempData["Hata"] = $"Yeni kod isteyebilmek için {bekleme} saniye bekleyiniz.";
        else if (await KodGonderAsync(kullanici))
            TempData["Basari"] = $"Yeni doğrulama kodu {kullanici.Email} adresine gönderildi.";

        return RedirectToAction(nameof(EpostaDogrula), new { email = kullanici.Email });
    }

    // ---------------- Şifremi unuttum ----------------
    // E-postaya 6 haneli kod gönderilir; kodla yeni şifre belirlenir.
    // Hesap olup olmadığı belli edilmez (her durumda aynı mesaj gösterilir).

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SifremiUnuttum(string? email) => View(new SifremiUnuttumViewModel { Email = email ?? "" });

    [HttpPost]
    [AllowAnonymous]
    [EnableRateLimiting(HizSiniriPolitikasi)]
    public async Task<IActionResult> SifremiUnuttum(SifremiUnuttumViewModel vm)
    {
        if (!ModelState.IsValid)
            return View(vm);

        var kullanici = await SifirlanabilirKullaniciAsync(vm.Email);
        // Son 60 saniyede kod gönderildiyse yenisi gönderilmez (önceki kod geçerli kalır)
        if (kullanici is not null && EpostaDogrulama.BeklemeSaniyesi(kullanici, DateTime.Now) == 0)
            await KodGonderAsync(kullanici, sifirlama: true);

        TempData["Bilgi"] ="Bu e-posta adresine kayıtlı bir hesap varsa şifre sıfırlama kodu gönderildi. Gereksiz (spam) klasörünü de kontrol ediniz.";
        return RedirectToAction(nameof(SifreSifirla), new { email = vm.Email.Trim().ToLowerInvariant() });
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SifreSifirla(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return RedirectToAction(nameof(SifremiUnuttum));
        return View(new SifreSifirlaViewModel { Email = email });
    }

    [HttpPost]
    [AllowAnonymous]
    public async Task<IActionResult> SifreSifirla(SifreSifirlaViewModel vm)
    {
        if (ModelState.GetFieldValidationState(nameof(vm.YeniSifre)) != ModelValidationState.Invalid
            && Dogrulama.SifreHatasi(vm.YeniSifre) is string sifreHatasi)
            ModelState.AddModelError(nameof(vm.YeniSifre), sifreHatasi);
        if (!ModelState.IsValid)
            return View(vm);

        var kullanici = await SifirlanabilirKullaniciAsync(vm.Email);
        var sonuc = kullanici is null ? KodSonucu.KodYok : dogrulama.Dogrula(kullanici, vm.Kod, DateTime.Now);
        if (sonuc != KodSonucu.Basarili)
        {
            if (kullanici is not null)
                await db.SaveChangesAsync(); // hatalı deneme sayısı
            ModelState.AddModelError(nameof(vm.Kod), sonuc switch
            {
                KodSonucu.Hatali => $"Kod hatalı. Kalan deneme hakkınız: {EpostaDogrulama.MaxDeneme - kullanici!.DogrulamaDenemeSayisi}.",
                KodSonucu.SuresiDoldu => "Kodun süresi doldu. Yeni kod isteyiniz.",
                KodSonucu.DenemeHakkiBitti => "Çok sayıda hatalı deneme yapıldı. Güvenliğiniz için bu kod iptal edildi; yeni kod isteyiniz.",
                _ => "Kod geçersiz. E-posta adresinizi kontrol edip yeni kod isteyiniz."
            });
            return View(vm);
        }

        kullanici!.SifreHash = hasher.HashPassword(kullanici, vm.YeniSifre);
        kullanici.SifreDegistirmeliMi = false;
        await db.SaveChangesAsync();
        girisKilidi.Temizle(kullanici.Email);
        log.LogInformation("Şifre e-posta koduyla sıfırlandı: {Email}", kullanici.Email);

        TempData["Basari"] = "Şifreniz değiştirildi. Yeni şifrenizle giriş yapabilirsiniz.";
        return RedirectToAction(nameof(Giris));
    }

    // ---------------- Üniversite hesabıyla giriş (SSO, OpenID Connect) ----------------

    [HttpGet]
    [AllowAnonymous]
    public IActionResult SsoGiris(string? returnUrl = null)
    {
        if (!sso.EtkinMi) return NotFound();
        var donus = Url.Action(nameof(SsoDonus), new { returnUrl });
        return Challenge(new AuthenticationProperties { RedirectUri = donus }, SsoAyarlari.Sema);
    }

    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> SsoDonus(string? returnUrl = null)
    {
        if (!sso.EtkinMi) return NotFound();

        var sonuc = await HttpContext.AuthenticateAsync(SsoAyarlari.HariciSema);
        await HttpContext.SignOutAsync(SsoAyarlari.HariciSema);
        if (!sonuc.Succeeded || sonuc.Principal is null)
        {
            TempData["Hata"] = $"{sso.Ad} ile giriş tamamlanamadı. Lütfen tekrar deneyiniz.";
            return RedirectToAction(nameof(Giris));
        }

        var email = sso.EpostaClaimleri
            .Select(c => sonuc.Principal.FindFirst(c)?.Value)
            .FirstOrDefault(v => v?.Contains('@') == true)?.Trim().ToLowerInvariant();
        var kullanici = email is null ? null : await KullaniciGetirAsync(k => k.Email == email);

        if (kullanici is null)
        {
            TempData["Hata"] = email is null
                ? "Üniversite hesabınızdan e-posta bilgisi alınamadı. Bilgi İşlem Daire Başkanlığı ile iletişime geçiniz."
                : $"{email} adresiyle kayıtlı bir hesap bulunamadı. Öğrenciyseniz önce \"Öğrenci Kaydı\" ile hesabınızı açınız.";
            return RedirectToAction(nameof(Giris));
        }
        if (!kullanici.AktifMi)
        {
            TempData["Hata"] = "Hesabınız pasif durumdadır. Staj komisyonu ile iletişime geçiniz.";
            return RedirectToAction(nameof(Giris));
        }

        // Üniversite hesabıyla giriş, e-posta adresinin sahibi olunduğunu zaten kanıtlar
        if (!kullanici.EpostaDogrulandiMi)
        {
            kullanici.EpostaDogrulandiMi = true;
            kullanici.DogrulamaKoduHash = null;
            kullanici.DogrulamaKoduSonGecerlilik = null;
        }
        kullanici.SonGirisTarihi = DateTime.Now;
        await db.SaveChangesAsync();
        await OturumAcAsync(kullanici, kalici: false);

        return !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : PanelineYonlendir(kullanici.Rol);
    }

    // ---------------- Profil ----------------

    [Authorize]
    public async Task<IActionResult> Profil()
    {
        var kullanici = await KullaniciGetirAsync(k => k.KullaniciID == User.KullaniciID());
        if (kullanici is null) return NotFound();
        return View(new ProfilViewModel { Kullanici = kullanici, Telefon = kullanici.Telefon });
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> TelefonGuncelle(string? telefon)
    {
        var kullanici = await db.Kullanicilar.FindAsync(User.KullaniciID());
        if (kullanici is null) return NotFound();
        kullanici.Telefon = string.IsNullOrWhiteSpace(telefon) ? null : telefon.Trim()[..Math.Min(20, telefon.Trim().Length)];
        await db.SaveChangesAsync();
        TempData["Basari"] = "İletişim bilginiz güncellendi.";
        return RedirectToAction(nameof(Profil));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> SifreDegistir([Bind(Prefix = "Sifre")] SifreDegistirViewModel vm)
    {
        var kullanici = await KullaniciGetirAsync(k => k.KullaniciID == User.KullaniciID());
        if (kullanici is null) return NotFound();

        if (ModelState.IsValid && hasher.VerifyHashedPassword(kullanici, kullanici.SifreHash, vm.MevcutSifre) == PasswordVerificationResult.Failed)
            ModelState.AddModelError("Sifre.MevcutSifre", "Mevcut şifreniz hatalı.");
        if (ModelState.IsValid && Dogrulama.SifreHatasi(vm.YeniSifre) is string kuralHatasi)
            ModelState.AddModelError("Sifre.YeniSifre", kuralHatasi);
        if (ModelState.IsValid && vm.YeniSifre == vm.MevcutSifre)
            ModelState.AddModelError("Sifre.YeniSifre", "Yeni şifre mevcut şifreyle aynı olamaz.");

        if (!ModelState.IsValid)
            return View(nameof(Profil), new ProfilViewModel { Kullanici = kullanici, Telefon = kullanici.Telefon, Sifre = vm });

        kullanici.SifreHash = hasher.HashPassword(kullanici, vm.YeniSifre);
        kullanici.SifreDegistirmeliMi = false;
        await db.SaveChangesAsync();

        // "Şifre değiştirmeli" bilgisini çerezden kaldırmak için oturum yenilenir
        await OturumAcAsync(kullanici, kalici: false);
        TempData["Basari"] = "Şifreniz değiştirildi.";
        return RedirectToAction(nameof(Profil));
    }

    // ---------------- Bildirimler ----------------

    [Authorize]
    public async Task<IActionResult> Bildirimler()
    {
        var liste = await db.Bildirimler.Where(b => b.KullaniciID == User.KullaniciID())
            .OrderByDescending(b => b.Tarih).Take(100).AsNoTracking().ToListAsync();
        return View(liste);
    }

    // Bildirime tıklanınca okundu işaretlenir ve ilgili sayfaya gidilir
    [HttpPost]
    [Authorize]
    public async Task<IActionResult> BildirimAc(int id)
    {
        var bildirim = await db.Bildirimler.FirstOrDefaultAsync(b => b.BildirimID == id && b.KullaniciID == User.KullaniciID());
        if (bildirim is null) return NotFound();
        bildirim.OkunduMu = true;
        await db.SaveChangesAsync();
        return !string.IsNullOrEmpty(bildirim.Link) && Url.IsLocalUrl(bildirim.Link)
            ? LocalRedirect(bildirim.Link)
            : RedirectToAction(nameof(Bildirimler));
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> TumunuOkundu()
    {
        await db.Bildirimler.Where(b => b.KullaniciID == User.KullaniciID() && !b.OkunduMu)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.OkunduMu, true));
        return RedirectToAction(nameof(Bildirimler));
    }

    // ---------------- Yardımcılar ----------------

    private Task<Kullanici?> KullaniciGetirAsync(System.Linq.Expressions.Expression<Func<Kullanici, bool>> kosul) =>
        db.Kullanicilar
            .Include(k => k.Ogrenci)
            .Include(k => k.KomisyonUyesi)
            .Include(k => k.IsyeriSorumlusu).ThenInclude(s => s!.Firma)
            .FirstOrDefaultAsync(kosul);

    private Task<Kullanici?> DogrulanmamisKullaniciAsync(string? email)
    {
        var e = email?.Trim().ToLowerInvariant() ?? "";
        return KullaniciGetirAsync(k => k.Email == e && !k.EpostaDogrulandiMi && k.Rol == Rol.Ogrenci);
    }

    private static string KilitMesaji(TimeSpan kalan) =>
        $"Bu hesaba çok sayıda hatalı giriş denemesi yapıldığı için giriş {Math.Max(1, (int)Math.Ceiling(kalan.TotalMinutes))} dakika süreyle kapatıldı. "
        + "Şifrenizi hatırlamıyorsanız \"Şifremi unuttum\" bağlantısını kullanabilirsiniz.";

    // Şifresi sıfırlanabilecek hesap: aktif ve e-postası doğrulanmış olmalı
    // (doğrulanmamış öğrenci, girişte zaten e-posta doğrulama sayfasına yönlendirilir)
    private Task<Kullanici?> SifirlanabilirKullaniciAsync(string? email)
    {
        var e = email?.Trim().ToLowerInvariant() ?? "";
        return KullaniciGetirAsync(k => k.Email == e && k.AktifMi && k.EpostaDogrulandiMi);
    }

    // Yeni kod üretir, kaydeder ve e-postayla gönderir. SMTP tanımlı değilse (demo) kod ekranda da gösterilir.
    private async Task<bool> KodGonderAsync(Kullanici kullanici, bool sifirlama = false)
    {
        var kod = dogrulama.KodOlustur(kullanici, DateTime.Now);
        await db.SaveChangesAsync();

        var (konu, metin, html) = sifirlama
            ? EpostaDogrulama.SifirlamaEpostasi(kullanici.AdSoyad, kod)
            : EpostaDogrulama.KodEpostasi(kullanici.AdSoyad, kod);
        try
        {
            await eposta.GonderAsync(kullanici.Email, konu, metin, html);
        }
        catch (Exception ex)
        {
            log.LogError(ex, "Kod e-postası gönderilemedi: {Email}", kullanici.Email);
            TempData["Hata"] = "Kod e-postası gönderilemedi. Birkaç dakika sonra \"Kodu tekrar gönder\" ile yeniden deneyiniz.";
            return false;
        }

        if (!eposta.SmtpTanimliMi && config.GetValue<bool>("DemoModu"))
            TempData["DemoKod"] = kod;
        return true;
    }

    private async Task OturumAcAsync(Kullanici kullanici, bool kalici)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.KullaniciID.ToString()),
            new(ClaimTypes.Name, kullanici.AdSoyad),
            new(ClaimTypes.Email, kullanici.Email),
            new(ClaimTypes.Role, kullanici.Rol.ToString()),
        };

        int? profilId = kullanici.Rol switch
        {
            Rol.Ogrenci => kullanici.Ogrenci?.OgrenciID,
            Rol.Komisyon => kullanici.KomisyonUyesi?.UyeID,
            Rol.IsyeriSorumlusu => kullanici.IsyeriSorumlusu?.SorumluID,
            _ => null
        };
        if (profilId.HasValue)
            claims.Add(new(OzelClaimler.ProfilID, profilId.Value.ToString()));
        if (kullanici.SifreDegistirmeliMi)
            claims.Add(new(OzelClaimler.SifreDegistirmeli, "true"));
        if (kullanici.Ogrenci?.MezunMu == true)
            claims.Add(new(OzelClaimler.Mezun, "true"));

        var kimlik = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(kimlik),
            new AuthenticationProperties { IsPersistent = kalici });
        await islemGunlugu.GirisAsync(HttpContext, kullanici, kullanici.Email, basarili: true);
    }

    private IActionResult PanelineYonlendir(Rol rol) =>
        RedirectToAction("Index", "Panel", new { area = Roller.AreaAdi(rol) });
}
