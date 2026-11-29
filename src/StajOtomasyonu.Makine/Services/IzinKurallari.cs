using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Services;

// Staj sırasında hastalık/mazeret nedeniyle gidilemeyen iş günleri stajın sonuna eklenir.
// Örn. 3 günlük sağlık raporu alan öğrencinin bitiş tarihi 3 iş günü ileri kayar.
// b.Izinler ve b.DefterGunleri yüklü olmalıdır.
public static class IzinKurallari
{
    // Makine Mühendisliği Bölüm Staj Yönergesi: mazeretli olarak 5 iş gününden fazla devamsızlık olan öğrencinin stajı başarısız sayılır
    public const int EnFazlaGun = 5;

    // İznin kapsadığı iş günleri: başlangıçtan itibaren ilk "gun" iş günü
    public static List<DateOnly> IzinGunleri(DateOnly baslangic, int gun, bool cumartesiDahil, ISet<DateOnly> tatiller) =>
        IsGunuHesaplayici.IsGunleri(baslangic, IsGunuHesaplayici.BitisTarihiHesapla(baslangic, gun, cumartesiDahil, tatiller), cumartesiDahil, tatiller).ToList();

    // İzinli günler kadar uzatılmış bitiş tarihi: mevcut bitişten sonraki "gun" iş günü
    public static DateOnly YeniBitisTarihi(StajBasvurusu b, int gun, ISet<DateOnly> tatiller) =>
        IsGunuHesaplayici.BitisTarihiHesapla(b.BitisTarihi.AddDays(1), gun, b.CumartesiDahilMi, tatiller);

    // Resmi tatil izinli gün sayılır: staj aralığına sonradan eklenen bir tatil, o gün normalde staj günüyse
    // stajı bir iş günü uzatır (toplam staj günü değişmez). Uzama yoksa null döner.
    public static readonly BasvuruDurumu[] TatilUzatilacakDurumlar =
    [
        BasvuruDurumu.Taslak, BasvuruDurumu.Gonderildi, BasvuruDurumu.EvrakEksik,
        BasvuruDurumu.KomisyonOnayladi, BasvuruDurumu.DevamEdiyor
    ];

    public static DateOnly? TatilUzatmasi(StajBasvurusu b, DateOnly tatil, ISet<DateOnly> eskiTatiller, ISet<DateOnly> yeniTatiller)
    {
        if (!TatilUzatilacakDurumlar.Contains(b.Durum)) return null;
        if (tatil < b.BaslangicTarihi || tatil > b.BitisTarihi) return null;
        // Pazar, (Cumartesi çalışılmıyorsa) Cumartesi veya zaten tatil olan gün stajı etkilemez
        if (!IsGunuHesaplayici.IsGunuMu(tatil, b.CumartesiDahilMi, eskiTatiller)) return null;
        return IsGunuHesaplayici.BitisTarihiHesapla(b.BitisTarihi.AddDays(1), 1, b.CumartesiDahilMi, yeniTatiller);
    }

    // haric: komisyonun onaylamakta olduğu talep (kendisiyle çakışma sayılmaz)
    public static string? Hata(StajBasvurusu b, DateOnly? baslangic, int gun, string? aciklama, ISet<DateOnly> tatiller, StajIzni? haric = null)
    {
        if (b.Durum != BasvuruDurumu.DevamEdiyor) return "İzin yalnızca devam eden staj için eklenebilir.";
        if (baslangic is not DateOnly t) return "İznin başladığı günü seçiniz.";
        if (gun < 1 || gun > EnFazlaGun) return $"İzinli gün sayısı 1 ile {EnFazlaGun} arasında olmalıdır.";
        if (string.IsNullOrWhiteSpace(aciklama)) return "İzin için kısa bir açıklama yazınız.";
        if (t < b.BaslangicTarihi || t > b.BitisTarihi)
            return $"İzin başlangıcı staj tarihleri ({b.BaslangicTarihi:dd.MM.yyyy} – {b.BitisTarihi:dd.MM.yyyy}) içinde olmalıdır.";
        if (tatiller.Contains(t)) return $"{t:dd.MM.yyyy} resmi tatildir; resmi tatiller zaten izinli sayılır ve staj gününe dahil edilmez, ayrıca izin girmeniz gerekmez.";
        if (!IsGunuHesaplayici.IsGunuMu(t, b.CumartesiDahilMi, tatiller)) return "İzin başlangıcı bir staj (iş) günü olmalıdır.";

        var kalan = IsGunuHesaplayici.IsGunuSay(t, b.BitisTarihi, b.CumartesiDahilMi, tatiller);
        if (gun > kalan)
            return $"Seçilen günden staj bitişine {kalan} iş günü var; izin bundan uzun olamaz. Kalan günler için yeni bir izin ekleyiniz.";

        var gunler = IzinGunleri(t, gun, b.CumartesiDahilMi, tatiller);
        // Resmi tatil kayıtları zaten iş günü değildir; çakışma kontrolüne girmez. Reddedilen talepler sayılmaz,
        // onay bekleyenler sayılır (aynı günler için ikinci talep gönderilemez).
        var oncekiler = b.Izinler.Where(i => i.Tur != IzinTuru.ResmiTatil && i.Durum != IzinDurumu.Reddedildi && !ReferenceEquals(i, haric))
            .SelectMany(i => IzinGunleri(i.BaslangicTarihi, i.GunSayisi, b.CumartesiDahilMi, tatiller)).ToHashSet();
        if (gunler.Any(oncekiler.Contains)) return "Bu tarihlerin bir kısmı için daha önce izin eklenmiş veya izin talebi gönderilmiş.";
        var toplam = oncekiler.Count + gun;
        if (toplam > EnFazlaGun)
            return $"Bölüm staj yönergesine göre mazeretli devamsızlık toplam {EnFazlaGun} iş gününü geçemez; bu izinle {toplam} iş günü olur (5 günü aşan devamsızlıkta staj başarısız sayılır).";

        var geldiOnayli = b.DefterGunleri.Where(g => gunler.Contains(g.Tarih) && g.DevamDurumu == DevamDurumu.Geldi && g.SorumluOnayi == GunOnayDurumu.Onaylandi)
            .Select(g => g.Tarih).Order().ToList();
        if (geldiOnayli.Count > 0)
            return $"{string.Join(", ", geldiOnayli.Select(g => g.ToString("dd.MM.yyyy")))} işyeri sorumlusunca \"geldi\" olarak onaylanmış; izinli sayılamaz.";
        return null;
    }
}
