namespace StajOtomasyonu.Web.Infrastructure;

// Yıl seçicilerinde arada boşluk kalmasın: en eski kayıtlı akademik yıldan içinde bulunulan akademik yıla kadar
// tüm yıllar listelenir (ör. 2015-2016 … 2026-2027), kaydı olmayan yıllar da seçilebilir.
public static class AkademikYillar
{
    // Eylül ve sonrası yeni akademik yıla sayılır (Aralık 2026 → 2026-2027)
    public static int SuAnkiBaslangicYili(DateTime bugun) => bugun.Month >= 9 ? bugun.Year : bugun.Year - 1;

    public static List<string> Tamamla(IEnumerable<string> kayitliYillar, DateTime? bugun = null)
    {
        var baslangiclar = kayitliYillar.Select(BaslangicYili).OfType<int>().ToList();
        var son = SuAnkiBaslangicYili(bugun ?? DateTime.Today);
        if (baslangiclar.Count > 0) son = Math.Max(son, baslangiclar.Max());
        var ilk = baslangiclar.Count > 0 ? Math.Min(baslangiclar.Min(), son) : son;

        return Enumerable.Range(ilk, son - ilk + 1).Reverse().Select(y => $"{y}-{y + 1}").ToList();
    }

    private static int? BaslangicYili(string yil) =>
        yil.Length >= 4 && int.TryParse(yil[..4], out var y) ? y : null;
}
