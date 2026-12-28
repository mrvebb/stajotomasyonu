namespace StajOtomasyonu.Web.Services;

// Fakülte Yönergesi 5-d: Pazar ve resmi tatiller sayılmaz; Cumartesi yalnızca
// kurumda çalışıldığı belgelenirse sayılır.
public static class IsGunuHesaplayici
{
    public static bool IsGunuMu(DateOnly tarih, bool cumartesiDahil, ISet<DateOnly> tatiller) =>
        tarih.DayOfWeek != DayOfWeek.Sunday
        && (cumartesiDahil || tarih.DayOfWeek != DayOfWeek.Saturday)
        && !tatiller.Contains(tarih);

    public static IEnumerable<DateOnly> IsGunleri(DateOnly baslangic, DateOnly bitis, bool cumartesiDahil, ISet<DateOnly> tatiller)
    {
        for (var t = baslangic; t <= bitis; t = t.AddDays(1))
            if (IsGunuMu(t, cumartesiDahil, tatiller))
                yield return t;
    }

    public static int IsGunuSay(DateOnly baslangic, DateOnly bitis, bool cumartesiDahil, ISet<DateOnly> tatiller) =>
        IsGunleri(baslangic, bitis, cumartesiDahil, tatiller).Count();

    // İstenen iş günü sayısının bitişe kadar sığdığı en geç başlangıç tarihi (takvimdeki üst sınır)
    public static DateOnly SonBaslangicHesapla(DateOnly bitis, int gunSayisi, bool cumartesiDahil, ISet<DateOnly> tatiller)
    {
        var sayac = 0;
        for (var t = bitis; ; t = t.AddDays(-1))
            if (IsGunuMu(t, cumartesiDahil, tatiller) && ++sayac >= gunSayisi)
                return t;
    }

    // Başlangıçtan itibaren istenen iş günü sayısını dolduran bitiş tarihi
    public static DateOnly BitisTarihiHesapla(DateOnly baslangic, int gunSayisi, bool cumartesiDahil, ISet<DateOnly> tatiller)
    {
        var t = baslangic;
        var sayac = 0;
        while (true)
        {
            if (IsGunuMu(t, cumartesiDahil, tatiller) && ++sayac == gunSayisi)
                return t;
            t = t.AddDays(1);
        }
    }
}
