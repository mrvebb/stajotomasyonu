using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Models.ViewModels;

public record BasvuruSatiri(
    int BasvuruID, string OgrenciAdSoyad, string OgrenciNo, string FirmaAdi,
    Enums.StajAsamasi StajAsamasi, Enums.BasvuruDurumu Durum,
    DateOnly BaslangicTarihi, DateOnly BitisTarihi, string Donem);

public class OgrenciPanelViewModel
{
    public Ogrenci Ogrenci { get; set; } = null!;
    public int GerekenToplamGun { get; set; }
    public int KabulEdilenToplamGun { get; set; }
    public int MinYariyil { get; set; }
    public bool BasvuruHakkiVar => Ogrenci.TamamlananYariyil >= MinYariyil;
    public List<StajBasvurusu> Basvurular { get; set; } = [];
}

public class KomisyonPanelViewModel
{
    public int BekleyenBasvuru { get; set; }
    public int OnayBekleyenFirma { get; set; }
    public int DegerlendirmeBekleyen { get; set; }
    public int BekleyenItiraz { get; set; }
    public int BekleyenIzin { get; set; }
    public List<BasvuruSatiri> BekleyenBasvurular { get; set; } = [];
}

public class SorumluPanelViewModel
{
    public string FirmaAdi { get; set; } = "";
    public int AktifStajyer { get; set; }
    public int OnayBekleyenGun { get; set; }
    public int Form4Bekleyen { get; set; }
    public List<StajyerSatiri> Stajyerler { get; set; } = [];
}

public record StajyerSatiri(
    int BasvuruID, string OgrenciAdSoyad, string Departman, Enums.StajAsamasi StajAsamasi,
    Enums.BasvuruDurumu Durum, DateOnly BaslangicTarihi, DateOnly BitisTarihi,
    int DoldurulanGun, int OnayBekleyenGun, int ToplamIsGunu);

public class KptoPanelViewModel
{
    public string Sekme { get; set; } = "giris";
    public string? Arama { get; set; }
    public DateOnly Bugun { get; set; }
    public int HatirlatmaGun { get; set; }
    public int CikisSuresiGun { get; set; }
    public List<StajBasvurusu> GirisBekleyen { get; set; } = [];
    public List<StajBasvurusu> CikisBekleyen { get; set; } = [];
    public List<StajBasvurusu> Tamamlanan { get; set; } = [];

    // Sigorta girişi yapılmış ama komisyona Excel listesiyle henüz gönderilmemiş öğrenciler
    public int KomisyonaGonderilmemis { get; set; }
    public List<SgkListesi> GonderilenListeler { get; set; } = [];
}

public class KptoDekontViewModel
{
    public string Sekme { get; set; } = "bekleyen";
    public string? Arama { get; set; }
    public int BekleyenSayisi { get; set; }
    public List<StajEvraki> Dekontlar { get; set; } = [];
    // Staj ücreti aldığını bildiren ama henüz (geçerli) dekont yüklemeyen öğrenciler
    public List<StajBasvurusu> DekontuBeklenenler { get; set; } = [];
}
