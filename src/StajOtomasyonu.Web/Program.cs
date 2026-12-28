using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using StajOtomasyonu.Web.Controllers;
using Microsoft.Extensions.WebEncoders;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Services;

var builder = WebApplication.CreateBuilder(args);

var turkce = new CultureInfo("tr-TR");
CultureInfo.DefaultThreadCurrentCulture = turkce;
CultureInfo.DefaultThreadCurrentUICulture = turkce;

// Bağlantı cümlesi appsettings.json'dan okunur. Docker'da ise ortam değişkeni
// (ConnectionStrings__StajDb) bu değeri ezer ve SQL Server konteynerine bağlanılır.
builder.Services.AddDbContext<StajDbContext>(o =>
    o.UseSqlServer(builder.Configuration.GetConnectionString("StajDb"),
        sql => sql.EnableRetryOnFailure(maxRetryCount: 10, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null)
            // Birden fazla alt liste (ör. evraklar + defter günleri) yüklenen sorgular, satır çoğalmasın diye
            // her liste için ayrı SQL sorgusuyla çalışır (EF "MultipleCollectionIncludeWarning" uyarısını da önler)
            .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

// Oturum çerezlerini şifreleyen anahtarlar. Docker'da bir volume'a yazılır ki
// konteyner yeniden başladığında kullanıcıların oturumu düşmesin.
var anahtarKlasoru = builder.Configuration["AnahtarKlasoru"];
if (!string.IsNullOrEmpty(anahtarKlasoru))
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(anahtarKlasoru));

builder.Services.AddScoped<IPasswordHasher<Kullanici>, PasswordHasher<Kullanici>>();

// Uygulama servisleri (iş kuralları, dosya ve bildirim işlemleri)
builder.Services.AddScoped<AyarServisi>();
builder.Services.AddScoped<IslemGunlugu>();
builder.Services.AddScoped<RaporPdfServisi>();
// QuestPDF: topluluk lisansı (akademik / küçük ölçekli kullanım için ücretsiz)
QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;
// Rapor, staj defteri biçimindeki gibi Times New Roman / Arial ile yazılır (Windows'ta yüklü sistem yazı tipleri)
QuestPDF.Settings.UseSystemFonts = true;
builder.Services.AddScoped<BasvuruKurallari>();
builder.Services.AddScoped<AnketServisi>();
builder.Services.AddScoped<BildirimServisi>();
builder.Services.AddSingleton<DosyaServisi>();
builder.Services.AddSingleton<EImzaServisi>();
builder.Services.AddScoped<EpostaDogrulama>();
builder.Services.AddScoped<OnayKoduServisi>();
builder.Services.AddSingleton<GirisKilidi>();
builder.Services.AddScoped<IstatistikServisi>();
builder.Services.AddScoped<BolumRaporServisi>();
builder.Services.AddHostedService<SgkHatirlatici>();

// E-posta (SMTP). Sunucu tanımlı değilse e-postalar App_Data/postakutusu klasörüne yazılır.
builder.Services.AddSingleton(builder.Configuration.GetSection("Eposta").Get<EpostaAyarlari>() ?? new EpostaAyarlari());
builder.Services.AddSingleton<EpostaServisi>();

var kimlik = builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.LoginPath = "/Hesap/Giris";
        o.LogoutPath = "/Hesap/Cikis";
        o.AccessDeniedPath = "/Hesap/ErisimEngellendi";
        o.Cookie.Name = "StajOtomasyonu.Oturum";
        o.Cookie.HttpOnly = true;
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        // Kaldırılan eski rollerle (ör. bölüm sekreteri) açılmış oturumlar geçersiz sayılır
        o.Events.OnValidatePrincipal = ctx =>
        {
            if (!Enum.TryParse<StajOtomasyonu.Web.Models.Enums.Rol>(ctx.Principal?.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value, out _))
                ctx.RejectPrincipal();
            return Task.CompletedTask;
        };
    });

// Üniversite hesabıyla giriş (OpenID Connect). Yalnızca appsettings "Sso" bölümü doldurulduğunda açılır.
// Kimlik sağlayıcıdan dönen kullanıcı geçici bir çereze yazılır; HesapController.SsoDonus onu sistemdeki hesapla eşleştirir.
var sso = builder.Configuration.GetSection("Sso").Get<SsoAyarlari>() ?? new SsoAyarlari();
builder.Services.AddSingleton(sso);
if (sso.EtkinMi)
{
    kimlik.AddCookie(SsoAyarlari.HariciSema, o =>
        {
            o.Cookie.Name = "StajOtomasyonu.Sso";
            o.ExpireTimeSpan = TimeSpan.FromMinutes(10);
        })
        .AddOpenIdConnect(SsoAyarlari.Sema, sso.Ad, o =>
        {
            o.SignInScheme = SsoAyarlari.HariciSema;
            o.Authority = sso.Authority;
            o.ClientId = sso.ClientId;
            o.ClientSecret = sso.ClientSecret;
            o.ResponseType = "code";
            o.UsePkce = true;
            o.CallbackPath = "/signin-sso";
            o.MapInboundClaims = false;
            o.GetClaimsFromUserInfoEndpoint = true;
            o.Scope.Clear();
            o.Scope.Add("openid");
            o.Scope.Add("profile");
            o.Scope.Add("email");
        });
}
builder.Services.AddAuthorization();

// Kayıt ve kod gönderimi: aynı IP adresinden 10 dakikada en fazla 10 istek (e-posta bombardımanını önler)
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(HesapController.HizSiniriPolitikasi, ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "bilinmiyor",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(10) }));
    o.OnRejected = async (ctx, iptal) =>
    {
        ctx.HttpContext.Response.ContentType = "text/plain; charset=utf-8";
        await ctx.HttpContext.Response.WriteAsync("Kısa sürede çok fazla istek gönderildi. Lütfen birkaç dakika sonra tekrar deneyiniz.", iptal);
    };
});

// Türkçe karakterler HTML'de &#x130; gibi kodlanmadan, olduğu gibi yazılsın
builder.Services.Configure<WebEncoderOptions>(o => o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

// Tüm POST isteklerinde CSRF (antiforgery) doğrulaması
builder.Services.AddControllersWithViews(o =>
{
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    o.Filters.Add<SifreDegistirmeFiltresi>();
    o.Filters.Add<MezunFiltresi>();
    o.Filters.Add<IslemKaydiFiltresi>();   // en içte: yalnızca gerçekten çalışan işlemler kaydedilir
});

var app = builder.Build();

// Uygulama ilk açıldığında veritabanını oluşturur/günceller ve demo verisini yükler.
// Böylece sunum yapılacak bilgisayarda elle SQL çalıştırmak gerekmez.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<StajDbContext>();
    await db.Database.MigrateAsync();
    var dosyaServisi = scope.ServiceProvider.GetRequiredService<DosyaServisi>();
    await DemoVeriYukleyici.YukleAsync(db, dosyaServisi, scope.ServiceProvider.GetRequiredService<EImzaServisi>());
    await DemoAnketleri.EkleAsync(db);
    await BelgeYukleyici.YukleAsync(db, dosyaServisi, Path.Combine(app.Environment.ContentRootPath, "Belgeler"));
    await Iller.FirmaSehirleriniDuzeltAsync(db);
    await YazimStandardi.UygulaAsync(db);
    // Demo staj defterlerinin günlük metinleri öğrencinin alanına uygun gerçekçi metinlerle güncellenir (imzalar yenilenir)
    await DefterMetinleri.UygulaAsync(db, scope.ServiceProvider.GetRequiredService<EImzaServisi>(), dosyaServisi,
        scope.ServiceProvider.GetRequiredService<RaporPdfServisi>());
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

// 404 gibi gövdesiz hata yanıtlarında boş sayfa yerine Türkçe durum sayfası gösterilir
app.UseStatusCodePagesWithReExecute("/Home/Durum", "?kod={0}");

// Not: Sunum bilgisayarında sertifika sorunu yaşamamak için uygulama yalnızca HTTP üzerinden çalışır.
app.UseRouting();
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Panel rotaları: /Ogrenci, /Komisyon (+ /Admin yönetim sayfaları), /Sorumlu, /Kpto
app.MapControllerRoute(
    name: "paneller",
    pattern: "{area:exists}/{controller=Panel}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
