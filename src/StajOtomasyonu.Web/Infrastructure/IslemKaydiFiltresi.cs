using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Infrastructure;

// İşlem geçmişi: veri değiştiren her istek (GET dışındaki her istek) bu filtreden geçer ve başarıyla tamamlanırsa
// işlemi yapan kişi, rolü, tarih-saat ve IP adresiyle kaydedilir. Yeni eklenen işlemler de kendiliğinden kayda girer.
// Form içerikleri, şifreler ve onay kodları kaydedilmez; yalnızca işlemin adı ve ilgili staj / kişi / kurum yazılır.
public class IslemKaydiFiltresi(StajDbContext db, IslemGunlugu gunluk) : IAsyncActionFilter
{
    // Ayrıca kaydedilenler (giriş) ve denetim açısından anlamı olmayanlar (bildirim okundu)
    private static readonly HashSet<string> Atlanacaklar = ["/Hesap/Giris", "/Hesap/BildirimAc", "/Hesap/TumunuOkundu"];

    // Bu alan/kontrolcülerde "id" staj başvurusunun numarasıdır
    private static readonly HashSet<string> BasvuruIdliKontrolculer =
        ["Ogrenci/Basvuru", "Komisyon/Basvurular", "Komisyon/Degerlendirme", "Kpto/Panel", "Sorumlu/Degerlendirme"];

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        var method = http.Request.Method;
        if (HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method)
            || context.ActionDescriptor is not ControllerActionDescriptor eylem)
        {
            await next();
            return;
        }

        var alan = context.RouteData.Values["area"] as string ?? "";
        var anahtar = $"{alan}/{eylem.ControllerName}/{eylem.ActionName}";
        if (Atlanacaklar.Contains(anahtar))
        {
            await next();
            return;
        }

        // Kişi ve hedef işlemden ÖNCE okunur: çıkışta oturum kapanır, silmede kayıt ortadan kalkar
        var kayit = IslemGunlugu.Hazirla(http);
        kayit.Kaynak = anahtar.TrimStart('/');
        var args = context.ActionArguments;
        try
        {
            (kayit.BasvuruID, kayit.Hedef) = await HedefBulAsync($"{alan}/{eylem.ControllerName}", eylem.ActionName, args);
        }
        catch (Exception) { /* hedef bulunamazsa işlem yine kaydedilir */ }
        if (kayit.KullaniciID is null && EpostaBul(args) is string eposta) kayit.Eposta = IslemGunlugu.Kisalt(eposta, 150);

        var tempData = (context.Controller as Controller)?.TempData;
        var oncedenHata = HataVar(tempData);

        var sonuc = await next();

        // Başarısız işlemler kaydedilmez: hata, form hatasıyla sayfanın yeniden gösterilmesi, 4xx/5xx yanıtı veya hata mesajı
        if (sonuc.Exception is not null && !sonuc.ExceptionHandled) return;
        if (sonuc.Result is ViewResult or PartialViewResult) return;
        if (sonuc.Result is Microsoft.AspNetCore.Mvc.Infrastructure.IStatusCodeActionResult { StatusCode: >= 400 }) return;
        if (!oncedenHata && HataVar(tempData)) return;

        // Yeni başvuruda numara işlemden sonra belli olur (yönlendirilen sayfanın id'si)
        if (kayit.BasvuruID is null && anahtar == "Ogrenci/Basvuru/Yeni"
            && sonuc.Result is RedirectToActionResult { RouteValues: { } rv } && rv.TryGetValue("id", out var yeniId)
            && int.TryParse(yeniId?.ToString(), out var bid))
        {
            try { (kayit.BasvuruID, kayit.Hedef) = await BasvuruAsync(bid); } catch (Exception) { }
        }

        kayit.Islem = IslemAdlari.Bul(anahtar, args);
        await gunluk.YazAsync(kayit);
    }

    private static bool HataVar(Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionary? t) =>
        t is not null && (t.Peek("Hata") is not null || t.Peek("Hatalar") is not null);

    private static string? EpostaBul(IDictionary<string, object?> args)
    {
        foreach (var (ad, deger) in args)
        {
            if (deger is string s && ad.Equals("email", StringComparison.OrdinalIgnoreCase)) return s.Trim().ToLowerInvariant();
            if (deger?.GetType().GetProperty("Email")?.GetValue(deger) is string e) return e.Trim().ToLowerInvariant();
        }
        return null;
    }

    private static int? Int(IDictionary<string, object?> args, string ad) =>
        args.FirstOrDefault(a => a.Key.Equals(ad, StringComparison.OrdinalIgnoreCase)).Value is int i ? i : null;

    private async Task<(int?, string?)> HedefBulAsync(string kontrolcu, string eylem, IDictionary<string, object?> args)
    {
        // 1) Staj başvurusuna bağlı işlemler
        int? basvuruId = Int(args, "basvuruId");
        if (basvuruId is null && BasvuruIdliKontrolculer.Contains(kontrolcu)) basvuruId = Int(args, "id");
        if (basvuruId is null && Int(args, "evrakId") is int evrak)
            basvuruId = await db.StajEvraklari.Where(x => x.EvrakID == evrak).Select(x => (int?)x.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null && Int(args, "gunId") is int gun)
            basvuruId = await db.StajDefteriGunleri.Where(x => x.GunID == gun).Select(x => (int?)x.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null && args.TryGetValue("gunIdleri", out var gunler) && gunler is int[] { Length: > 0 } dizi)
            basvuruId = await db.StajDefteriGunleri.Where(x => x.GunID == dizi[0]).Select(x => (int?)x.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null && Int(args, "ekId") is int ek)
            basvuruId = await db.DefterEkleri.Where(x => x.EkID == ek).Select(x => (int?)x.Gun.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null && Int(args, "itirazId") is int itiraz)
            basvuruId = await db.Itirazlar.Where(x => x.ItirazID == itiraz).Select(x => (int?)x.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null && Int(args, "izinId") is int izin)
            basvuruId = await db.StajIzinleri.Where(x => x.IzinID == izin).Select(x => (int?)x.BasvuruID).FirstOrDefaultAsync();
        if (basvuruId is null)
            foreach (var deger in args.Values)
                if (deger?.GetType().GetProperty("BasvuruID")?.GetValue(deger) is int b && b > 0) { basvuruId = b; break; }

        if (basvuruId is int bid) return await BasvuruAsync(bid);

        // 2) Kişi ve kurum kayıtları (yönetim sayfaları)
        var id = Int(args, "id");
        string? hedef = (kontrolcu, id) switch
        {
            ("Admin/Firmalar" or "Komisyon/Firmalar", int i) => await db.Firmalar.Where(x => x.FirmaID == i).Select(x => x.FirmaAdi).FirstOrDefaultAsync(),
            ("Admin/Ogrenciler", int i) => await db.Ogrenciler.Where(x => x.OgrenciID == i)
                .Select(x => x.Kullanici.Ad + " " + x.Kullanici.Soyad + " (" + x.OgrenciNo + ")").FirstOrDefaultAsync(),
            ("Admin/Sorumlular", int i) => await db.IsyeriSorumlulari.Where(x => x.SorumluID == i)
                .Select(x => x.Kullanici.Ad + " " + x.Kullanici.Soyad + " · " + x.Firma.FirmaAdi).FirstOrDefaultAsync(),
            ("Admin/Komisyon", int i) => await db.KomisyonUyeleri.Where(x => x.UyeID == i)
                .Select(x => x.Kullanici.Ad + " " + x.Kullanici.Soyad).FirstOrDefaultAsync(),
            ("Admin/KptoPersoneli" or "Admin/BolumBaskani" or "Admin/Kullanicilar", int i) => await db.Kullanicilar.Where(x => x.KullaniciID == i)
                .Select(x => x.Ad + " " + x.Soyad + " (" + x.Email + ")").FirstOrDefaultAsync(),
            _ => null
        };

        // Yeni kayıt formlarında ad / kurum adı formdan okunur
        if (hedef is null)
            foreach (var deger in args.Values)
            {
                if (deger is null || deger is string || deger.GetType().IsPrimitive) continue;
                var t = deger.GetType();
                if (t.GetProperty("FirmaAdi")?.GetValue(deger) is string firma && !string.IsNullOrWhiteSpace(firma)
                    && !kontrolcu.StartsWith("Ogrenci/")) { hedef = firma.Trim(); break; }
                if (t.GetProperty("Ad")?.GetValue(deger) is string ad && t.GetProperty("Soyad")?.GetValue(deger) is string soyad)
                { hedef = $"{ad} {soyad}".Trim(); break; }
                if (t.GetProperty("Baslik")?.GetValue(deger) is string baslik && !string.IsNullOrWhiteSpace(baslik)) { hedef = baslik.Trim(); break; }
            }
        return (null, hedef);
    }

    private async Task<(int?, string?)> BasvuruAsync(int id)
    {
        var b = await db.StajBasvurulari.Where(x => x.BasvuruID == id)
            .Select(x => new { x.Ogrenci.Kullanici.Ad, x.Ogrenci.Kullanici.Soyad, x.Ogrenci.OgrenciNo, x.StajAsamasi, x.Donem.AkademikYil })
            .AsNoTracking().FirstOrDefaultAsync();
        return b is null ? (id, null) : (id, $"{b.Ad} {b.Soyad} ({b.OgrenciNo}) · {b.StajAsamasi.GorunenAd()} · {b.AkademikYil}");
    }
}

// İşlemlerin işlem geçmişinde görünen adları
public static class IslemAdlari
{
    private static bool Bool(IDictionary<string, object?> a, string ad) => a.TryGetValue(ad, out var v) && v is true;
    private static string Enum(IDictionary<string, object?> a, string ad) => a.TryGetValue(ad, out var v) && v is System.Enum e ? e.GorunenAd() : "";

    private static readonly Dictionary<string, Func<IDictionary<string, object?>, string>> Adlar = new()
    {
        // Komisyon yönetim sayfaları
        ["Admin/Ayarlar/Index"] = _ => "Sistem ayarları güncellendi",
        ["Admin/Basvurular/AsilTeslim"] = _ => "Evrakın aslı teslim alındı",
        ["Admin/Belgeler/Yukle"] = _ => "Belge yüklendi",
        ["Admin/Belgeler/Duzenle"] = _ => "Belge düzenlendi",
        ["Admin/Belgeler/Sil"] = _ => "Belge silindi",
        ["Admin/BolumBaskani/Yeni"] = _ => "Bölüm başkanı hesabı eklendi",
        ["Admin/BolumBaskani/Duzenle"] = _ => "Bölüm başkanı bilgileri düzenlendi",
        ["Admin/Donemler/Yeni"] = _ => "Akademik dönem eklendi",
        ["Admin/Donemler/Duzenle"] = _ => "Akademik dönem düzenlendi",
        ["Admin/Duyurular/Yeni"] = _ => "Duyuru eklendi",
        ["Admin/Duyurular/Duzenle"] = _ => "Duyuru düzenlendi",
        ["Admin/Duyurular/Sil"] = _ => "Duyuru silindi",
        ["Admin/Firmalar/Yeni"] = _ => "Kurum eklendi",
        ["Admin/Firmalar/Duzenle"] = _ => "Kurum bilgileri düzenlendi",
        ["Admin/Komisyon/Yeni"] = _ => "Komisyon üyesi eklendi",
        ["Admin/Komisyon/Duzenle"] = _ => "Komisyon üyesi bilgileri düzenlendi",
        ["Admin/KptoPersoneli/Yeni"] = _ => "KPTO personeli eklendi",
        ["Admin/KptoPersoneli/Duzenle"] = _ => "KPTO personeli bilgileri düzenlendi",
        ["Admin/Kullanicilar/SifreSifirla"] = _ => "Kullanıcı şifresi sıfırlandı",
        ["Admin/Kullanicilar/Aktiflik"] = _ => "Kullanıcı hesabı aktif / pasif yapıldı",
        ["Admin/Ogrenciler/Yeni"] = _ => "Öğrenci eklendi",
        ["Admin/Ogrenciler/Duzenle"] = _ => "Öğrenci bilgileri düzenlendi",
        ["Admin/Sorumlular/Yeni"] = _ => "İş yeri sorumlusu eklendi",
        ["Admin/Sorumlular/Duzenle"] = _ => "İş yeri sorumlusu bilgileri düzenlendi",
        ["Admin/Tatiller/Ekle"] = _ => "Resmî tatil eklendi",
        ["Admin/Tatiller/Sil"] = _ => "Resmî tatil silindi",

        // Komisyon
        ["Komisyon/Basvurular/EvrakKarar"] = a => Bool(a, "onay") ? "Evrak onaylandı" : "Evrak reddedildi",
        ["Komisyon/Basvurular/Karar"] = a => $"Başvuru kararı verildi: {Enum(a, "sonuc")}",
        ["Komisyon/Degerlendirme/Mulakat"] = _ => "Mülakat tarihi belirlendi",
        ["Komisyon/Degerlendirme/Karar"] = a => $"Staj değerlendirme kararı verildi: {Enum(a, "sonuc")}",
        ["Komisyon/Firmalar/Karar"] = a => $"Kurum onay kararı verildi: {Enum(a, "durum")}",
        ["Komisyon/Itirazlar/Karar"] = a => Bool(a, "kabul") ? "İtiraz kabul edildi" : "İtiraz reddedildi",
        ["Komisyon/Izinler/Karar"] = a => Bool(a, "onay") ? "İzin talebi onaylandı" : "İzin talebi reddedildi",

        // KPTO
        ["Kpto/Panel/KomisyonaGonder"] = _ => "SGK listesi komisyona gönderildi",
        ["Kpto/Panel/Giris"] = _ => "SGK işe giriş kaydedildi",
        ["Kpto/Panel/Cikis"] = _ => "SGK işten ayrılış kaydedildi",
        ["Kpto/Panel/SigortaUzat"] = a => a.TryGetValue("ekGun", out var g) && g is int and > 0 ? $"Sigorta bitişine {g} gün eklendi (staj tarihleri değişmedi)" : "Sigorta bitişine eklenen gün kaldırıldı",
        ["Kpto/Panel/GeriAl"] = a => a.TryGetValue("islem", out var i) && i as string == "cikis" ? "SGK işten ayrılış kaydı geri alındı" : "SGK işe giriş kaydı geri alındı",
        ["Kpto/Panel/DekontKarar"] = a => Bool(a, "onay") ? "Staj ücreti dekontu onaylandı" : "Staj ücreti dekontu reddedildi",

        // Öğrenci
        ["Ogrenci/Basvuru/Yeni"] = _ => "Staj başvurusu oluşturuldu (taslak)",
        ["Ogrenci/Basvuru/Duzenle"] = _ => "Staj başvurusu düzenlendi",
        ["Ogrenci/Basvuru/EvrakYukle"] = _ => "Evrak yüklendi",
        ["Ogrenci/Basvuru/UcretBeyani"] = a => Bool(a, "aliyor") ? "Staj ücreti beyanı: ücret alıyor" : "Staj ücreti beyanı: ücret almıyor",
        ["Ogrenci/Basvuru/IzinEkle"] = _ => "İzin talebi oluşturuldu",
        ["Ogrenci/Basvuru/EvrakSil"] = _ => "Evrak silindi",
        ["Ogrenci/Basvuru/Gonder"] = _ => "Başvuru komisyona gönderildi",
        ["Ogrenci/Basvuru/Sil"] = _ => "Taslak başvuru silindi",
        ["Ogrenci/Basvuru/Baslat"] = _ => "Staja başlandı",
        ["Ogrenci/Basvuru/RaporTeslim"] = _ => "Staj defteri komisyona gönderildi (ön izleme onaylandı)",
        ["Ogrenci/Basvuru/Anket"] = _ => "İş yeri anketi dolduruldu",
        ["Ogrenci/Basvuru/Iptal"] = _ => "Staj iptal edildi",
        ["Ogrenci/Defter/Gun"] = _ => "Defter günü kaydedildi",
        ["Ogrenci/Defter/EkYukle"] = _ => "Defter gününe ek yüklendi",
        ["Ogrenci/Defter/EkSil"] = _ => "Defter eki silindi",
        ["Ogrenci/FirmaHavuzu/Basvur"] = _ => "Staj ilanına başvuruldu",
        ["Ogrenci/FirmaHavuzu/GeriCek"] = _ => "İlan başvurusu geri çekildi",
        ["Ogrenci/Sonuclar/Itiraz"] = _ => "Staj sonucuna itiraz edildi",

        // İş yeri sorumlusu
        ["Sorumlu/Defter/Gelmedi"] = _ => "Öğrenci gelmedi olarak işaretlendi",
        ["Sorumlu/Defter/Onayla"] = a => $"Defter günü onaylandı (e-imza): {Enum(a, "devamDurumu")}",
        ["Sorumlu/Defter/TopluOnay"] = a => a.TryGetValue("gunIdleri", out var g) && g is int[] d ? $"{d.Length} defter günü toplu onaylandı (e-imza)" : "Defter günleri toplu onaylandı (e-imza)",
        ["Sorumlu/Defter/DuzeltmeIste"] = _ => "Defter gününde düzeltme istendi",
        ["Sorumlu/Degerlendirme/Form"] = _ => "İş yeri değerlendirme formu (Form 4) onaylandı (e-imza)",
        ["Sorumlu/Degerlendirme/EvrakYukle"] = a => a.TryGetValue("kod", out var k) && k is string kod ? $"{kod} yüklendi" : "Evrak yüklendi",
        ["Sorumlu/Ilanlar/Yeni"] = _ => "Staj ilanı oluşturuldu",
        ["Sorumlu/Ilanlar/Duzenle"] = _ => "Staj ilanı düzenlendi",
        ["Sorumlu/Ilanlar/YayinDurumu"] = _ => "Staj ilanı yayına alındı / yayından kaldırıldı",
        ["Sorumlu/Ilanlar/Sil"] = _ => "Staj ilanı silindi",
        ["Sorumlu/Ilanlar/Kabul"] = _ => "İlan başvurusu kabul edildi",
        ["Sorumlu/Ilanlar/Reddet"] = _ => "İlan başvurusu reddedildi",
        ["Sorumlu/OnayKodu/Gonder"] = _ => "E-imza onay kodu istendi",

        // Hesap
        ["/Hesap/Cikis"] = _ => "Çıkış yapıldı",
        ["/Hesap/Kayit"] = _ => "Öğrenci hesabı oluşturuldu",
        ["/Hesap/EpostaDogrula"] = _ => "E-posta adresi doğrulandı",
        ["/Hesap/KoduTekrarGonder"] = _ => "Doğrulama kodu yeniden istendi",
        ["/Hesap/SifremiUnuttum"] = _ => "Şifre sıfırlama kodu istendi",
        ["/Hesap/SifreSifirla"] = _ => "Şifre sıfırlandı (e-posta kodu ile)",
        ["/Hesap/TelefonGuncelle"] = _ => "Telefon numarası güncellendi",
        ["/Hesap/SifreDegistir"] = _ => "Şifre değiştirildi",
    };

    public static string Bul(string anahtar, IDictionary<string, object?> args) =>
        Adlar.TryGetValue(anahtar, out var f) ? f(args) : anahtar.Trim('/').Replace("/", " · ");
}
