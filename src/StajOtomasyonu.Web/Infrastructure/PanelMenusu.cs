using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Infrastructure;

// Area null ise rolün kendi paneli (area) kullanılır; "" ortak sayfalardır (ör. Profil).
// Grup doluysa menüde öğenin üstünde bir ara başlık gösterilir.
public record MenuOgesi(string Baslik, string Ikon, string Controller, string Action = "Index", string? Area = null, string? Grup = null);

public static class PanelMenusu
{
    public static string PanelAdi(Rol rol) => rol switch
    {
        Rol.Ogrenci => "Öğrenci Paneli",
        Rol.Komisyon => "Staj Komisyonu Paneli",
        Rol.IsyeriSorumlusu => "İş Yeri Sorumlusu Paneli",
        Rol.Kpto => "KPTO Paneli",
        Rol.BolumBaskani => "Bölüm Başkanlığı Paneli",
        _ => ""
    };

    private static readonly MenuOgesi Profil = new("Profilim", "bi-person-circle", "Hesap", "Profil", "");
    private static readonly MenuOgesi Bildirimler = new("Bildirimler", "bi-bell", "Hesap", "Bildirimler", "");
    private static readonly MenuOgesi Istatistik = new("İstatistik ve Raporlar", "bi-graph-up", "Raporlar", "Istatistik", "");
    private static readonly MenuOgesi Mezuniyet = new("Mezuniyet Kontrolü", "bi-mortarboard-fill", "Raporlar", "Mezuniyet", "");

    // Komisyonun yönetim sayfaları (eskiden bölüm sekreterinin yaptığı işler) "Admin" area'sındadır
    private const string Yonetim = "Admin";

    // Mezun öğrenci yalnızca geçmiş staj bilgilerini görüntüler (yeni başvuru ve ilan sayfaları gösterilmez)
    private static readonly HashSet<string> MezunMenusu = ["Panel", "Başvurularım", "Staj Defterim", "Sonuçlarım", "Bildirimler", "Profilim"];

    public static IReadOnlyList<MenuOgesi> Ogeler(Rol rol, bool mezun) =>
        mezun && rol == Rol.Ogrenci ? Ogeler(rol).Where(o => MezunMenusu.Contains(o.Baslik)).ToList() : Ogeler(rol);

    public static IReadOnlyList<MenuOgesi> Ogeler(Rol rol) => rol switch
    {
        Rol.Ogrenci =>
        [
            new("Panel", "bi-speedometer2", "Panel"),
            new("Yeni Başvuru", "bi-plus-circle", "Basvuru", "Yeni"),
            new("Başvurularım", "bi-folder2-open", "Basvuru"),
            new("Staj Defterim", "bi-journal-text", "Defter"),
            new("Kurum Havuzu ve İlanlar", "bi-briefcase", "FirmaHavuzu"),
            new("İlan Başvurularım", "bi-send-check", "FirmaHavuzu", "Basvurularim"),
            new("Sonuçlarım", "bi-award", "Sonuclar"),
            Bildirimler,
            Profil,
        ],
        Rol.Komisyon =>
        [
            new("Panel", "bi-speedometer2", "Panel"),
            new("Başvuru İnceleme", "bi-hourglass-split", "Basvurular"),
            new("Kurum Uygunluk", "bi-buildings", "Firmalar"),
            new("Staj Değerlendirme", "bi-clipboard-check", "Degerlendirme"),
            new("İtirazlar", "bi-chat-left-text", "Itirazlar"),
            new("İzin Talepleri", "bi-bandaid", "Izinler"),
            new("SGK Giriş Listeleri", "bi-file-earmark-excel", "SgkListeleri"),
            new("Yıllara Göre Takip", "bi-bar-chart", "Takip"),
            new("Staj Arşivi", "bi-archive", "Arsiv"),
            Istatistik,
            Mezuniyet,
            new("Tüm Başvurular", "bi-folder2-open", "Basvurular", Area: Yonetim, Grup: "Yönetim"),
            new("Öğrenciler", "bi-mortarboard", "Ogrenciler", Area: Yonetim),
            new("Kurum Kayıtları", "bi-building-gear", "Firmalar", Area: Yonetim),
            new("İş Yeri Sorumluları", "bi-person-badge", "Sorumlular", Area: Yonetim),
            new("Komisyon Üyeleri", "bi-people", "Komisyon", Area: Yonetim),
            new("KPTO Personeli", "bi-shield-check", "KptoPersoneli", Area: Yonetim),
            new("Bölüm Başkanı", "bi-person-workspace", "BolumBaskani", Area: Yonetim),
            new("Akademik Dönemler", "bi-calendar3", "Donemler", Area: Yonetim),
            new("Resmi Tatiller", "bi-calendar-x", "Tatiller", Area: Yonetim),
            new("Duyurular", "bi-megaphone", "Duyurular", Area: Yonetim),
            new("Belgeler ve Formlar", "bi-paperclip", "Belgeler", Area: Yonetim),
            new("Sistem Ayarları", "bi-gear", "Ayarlar", Area: Yonetim),
            new("İşlem Geçmişi", "bi-clock-history", "IslemGecmisi", Area: Yonetim),
            Bildirimler with { Grup = "Hesap" },
            Profil,
        ],
        Rol.IsyeriSorumlusu =>
        [
            new("Panel", "bi-speedometer2", "Panel"),
            new("Stajyerlerim", "bi-people", "Stajyerler"),
            new("Defter Onayları", "bi-journal-check", "Defter"),
            new("Değerlendirme (Form 4)", "bi-clipboard-data", "Degerlendirme"),
            new("Staj İlanlarım", "bi-megaphone", "Ilanlar"),
            Bildirimler,
            Profil,
        ],
        Rol.Kpto =>
        [
            new("Sigorta (SGK) İşlemleri", "bi-shield-check", "Panel"),
            new("Staj Ücreti Dekontları", "bi-receipt", "Panel", "Dekontlar"),
            Bildirimler,
            Profil,
        ],
        // Bölüm başkanı hiçbir kaydı değiştirmez; tüm sayfalar salt okunurdur
        Rol.BolumBaskani =>
        [
            new("Genel Bakış", "bi-speedometer2", "Panel"),
            new("Tüm Stajlar", "bi-folder2-open", "Stajlar", Grup: "Stajlar"),
            new("Staj Arşivi", "bi-archive", "Arsiv"),
            new("İşlem Geçmişi", "bi-clock-history", "IslemGecmisi"),
            new("Öğrenciler ve Mezuniyet", "bi-mortarboard", "Raporlar", "Mezuniyet", ""),
            new("SGK Takibi", "bi-shield-check", "Sgk"),
            new("Staj Kurumları", "bi-buildings", "Firmalar", Grup: "Başarı Raporları"),
            new("Komisyon Üyeleri", "bi-people", "Komisyon"),
            new("İş Yeri Sorumluları", "bi-person-badge", "Sorumlular"),
            Istatistik with { Baslik = "Dönem İstatistikleri" },
            Bildirimler with { Grup = "Hesap" },
            Profil,
        ],
        _ => []
    };
}
