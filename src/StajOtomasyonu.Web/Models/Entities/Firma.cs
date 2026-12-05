using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

public class Firma
{
    public int FirmaID { get; set; }
    public string FirmaAdi { get; set; } = null!;
    public FaaliyetAlani FaaliyetAlani { get; set; }
    // FaaliyetAlani "Diğer" ise elle yazılan alan (ör. Yapay Zekâ); ekranlarda FaaliyetAlaniAdi() ile gösterilir
    public string? FaaliyetAlaniDiger { get; set; }
    public string? Sektor { get; set; }
    public string Adres { get; set; } = null!;
    public string Sehir { get; set; } = null!;
    public string Ulke { get; set; } = "Türkiye";

    // SSS: yurt dışı stajlarda SGK üniversite tarafından karşılanmaz
    public bool YurtDisiMi { get; set; }

    // Özel / Devlet / Üniversite. Fakülte Yönergesi 7-d: stajlardan yalnızca biri üniversite kurumunda yapılabilir
    public KurumTuru KurumTuru { get; set; } = KurumTuru.Ozel;

    public string? Telefon { get; set; }
    public string? Eposta { get; set; }

    // Komisyonun staj yeri uygunluk kararı; onaylı firma sonraki yıllarda tekrar kullanılabilir
    public FirmaOnayDurumu OnayDurumu { get; set; } = FirmaOnayDurumu.Beklemede;
    public string? OnayAciklamasi { get; set; }

    public ICollection<IsyeriSorumlusu> Sorumlular { get; set; } = new List<IsyeriSorumlusu>();
    public ICollection<StajBasvurusu> Basvurular { get; set; } = new List<StajBasvurusu>();
    public ICollection<StajIlani> Ilanlar { get; set; } = new List<StajIlani>();
}
