using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Bölüm başkanı panelindeki salt okunur raporlar

// Dikkat gerektiren bir staj: neden ve kaç gündür beklediği
public record DikkatSatiri(BasvuruSatiri Basvuru, string Neden, int Gun, bool Kritik);

public class BolumPanelViewModel
{
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];

    public BasariSatiri Genel { get; set; } = new("Genel", 0, 0, 0, 0);
    public int ToplamOgrenci { get; set; }
    public int MezuniyetUygun { get; set; }
    public int StajdaOlan { get; set; }
    public int ToplamBasvuru { get; set; }
    public int FirmaSayisi { get; set; }
    public int OnayBekleyenFirma { get; set; }

    // Komisyon ve iş yeri iş yükü
    public int IncelenecekBasvuru { get; set; }
    public int DegerlendirmeBekleyen { get; set; }
    public int BekleyenItiraz { get; set; }
    public int OnayBekleyenDefterGunu { get; set; }

    // SGK
    public int SgkGirisBekleyen { get; set; }
    public int SgkCikisBekleyen { get; set; }
    public int SgkGeciken { get; set; }

    public List<SayimSatiri> DurumDagilimi { get; set; } = [];
    public List<BasariSatiri> Donemler { get; set; } = [];
    public List<BasariSatiri> Asamalar { get; set; } = [];
    public List<DikkatSatiri> Dikkat { get; set; } = [];
}

public record FirmaRaporSatiri(
    int FirmaID, string FirmaAdi, string Sehir, FaaliyetAlani Alan, FirmaOnayDurumu Onay, bool YurtDisi, bool UniversiteKurumu,
    int SorumluSayisi, int StajyerSayisi, int DevamEden, BasariSatiri Basari, double? OrtalamaPuan, int UcretliStaj);

public class FirmaRaporViewModel
{
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];
    public string? Arama { get; set; }
    public FirmaOnayDurumu? Onay { get; set; }
    public FaaliyetAlani? Alan { get; set; }
    public string Siralama { get; set; } = "stajyer";
    public List<FirmaRaporSatiri> Satirlar { get; set; } = [];
}

// Form 4'teki ölçütlerin ortalaması
public record PuanOrtalamasi(string Olcut, double Ortalama);

public class FirmaDetayViewModel
{
    public Firma Firma { get; set; } = null!;
    public FirmaRaporSatiri Ozet { get; set; } = null!;
    public List<SorumluRaporSatiri> Sorumlular { get; set; } = [];
    public List<PuanOrtalamasi> Puanlar { get; set; } = [];
    public List<BasvuruSatiri> Stajlar { get; set; } = [];
}

public record KomisyonRaporSatiri(
    int UyeID, string AdSoyad, string Unvan, KomisyonGorevi Gorev, bool Aktif, DateTime? SonGiris,
    int BasvuruKarari, int Onay, int EvrakEksik, int Ret, double? OrtalamaIncelemeGun,
    int FinalKarari, int Basarili, int Basarisiz, int Duzeltme,
    int ItirazKarari, int ItirazKabul, DateTime? SonKarar)
{
    public int ToplamKarar => BasvuruKarari + FinalKarari + ItirazKarari;
    public double? BasariOrani => Basarili + Basarisiz == 0 ? null : 100.0 * Basarili / (Basarili + Basarisiz);
}

public class KomisyonRaporViewModel
{
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];
    public List<KomisyonRaporSatiri> Satirlar { get; set; } = [];
}

public record SorumluRaporSatiri(
    int SorumluID, string AdSoyad, string? Unvan, int FirmaID, string FirmaAdi, MezuniyetBolumu Bolum, string Universite, bool Aktif,
    int StajyerSayisi, int OnaylananGun, int BekleyenGun, int DuzeltmeGun, double? OrtalamaOnayGun,
    int Form4Sayisi, double? OrtalamaPuan, BasariSatiri Basari);

public class SorumluRaporViewModel
{
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];
    public string? Arama { get; set; }
    public List<SorumluRaporSatiri> Satirlar { get; set; } = [];
}

public record SgkSatiri(StajBasvurusu Basvuru, DateOnly? SonGun, SgkAciliyet Aciliyet);

public class SgkRaporViewModel
{
    public string Sekme { get; set; } = "giris"; // giris | cikis | tamamlanan | yurtdisi
    public string? Yil { get; set; }
    public List<string> Yillar { get; set; } = [];
    public string? Arama { get; set; }
    public DateOnly Bugun { get; set; }

    public int GirisBekleyen { get; set; }
    public int CikisBekleyen { get; set; }
    public int Tamamlanan { get; set; }
    public int YurtDisi { get; set; }
    public int Geciken { get; set; }

    // KPTO performansı: girişi zamanında (staj başlamadan) yapılan stajların oranı
    public int ZamanindaGiris { get; set; }
    public int GecGiris { get; set; }
    public double? OrtalamaGirisOnceGun { get; set; }
    public int UcretliStaj { get; set; }
    public int DekontBekleyen { get; set; }

    public List<SgkSatiri> Satirlar { get; set; } = [];
}

public class BolumOgrenciDetayViewModel
{
    public Ogrenci Ogrenci { get; set; } = null!;
    public MezuniyetDurumu Mezuniyet { get; set; } = null!;
}
