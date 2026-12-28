using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Models.Entities;

// Merkez tablo: bir öğrencinin bir stajı (Staj 1 veya Staj 2)
public class StajBasvurusu
{
    public int BasvuruID { get; set; }
    public int OgrenciID { get; set; }
    public int FirmaID { get; set; }
    public int? SorumluID { get; set; }
    public int DonemID { get; set; }

    // Firma havuzundaki ilana başvurup kabul edilen öğrencinin bu ilandan hazırladığı staj başvurusu
    public int? IlanBasvuruID { get; set; }
    public IlanBasvurusu? IlanBasvurusu { get; set; }

    public StajAsamasi StajAsamasi { get; set; }
    public StajTuru StajTuru { get; set; }
    public StajDonemiTipi StajDonemiTipi { get; set; }

    // Öğrenci Beyan ve Taahhütnamesi: genel sağlık sigortası durumu (eski başvurularda boş olabilir)
    public SigortaBeyani? SigortaBeyani { get; set; }

    // Öğrencinin "alttan devam zorunluluğu olan dersim yok" beyanı. 4. sınıf öğrencisi bu beyanla, dönem açılmasını
    // beklemeden istediği zaman staj yapabilir; transkript zorunludur ve komisyon beyanı transkriptten kontrol eder.
    public bool DevamZorunluDersYok { get; set; }

    // Rehber 1: Staj 1 ve Staj 2 aynı firmada ise farklı departmanda olmalı
    public string Departman { get; set; } = null!;

    public DateOnly BaslangicTarihi { get; set; }
    public DateOnly BitisTarihi { get; set; }

    // Fakülte Yönergesi 5-d: Cumartesi çalışılıyorsa belgelendirilerek sayılır
    public bool CumartesiDahilMi { get; set; }

    // Pazar ve resmi tatiller düşülerek hesaplanan iş günü
    public int ToplamIsGunu { get; set; }

    // Komisyonun kabul ettiği gün sayısı: başarılı stajda tüm iş günleri, başarısızda 0
    public int? KabulEdilenGunSayisi { get; set; }

    // Hastalık/mazeret izniyle stajın sonuna eklenen iş günü. Bitiş tarihi bu kadar uzatılır;
    // ToplamIsGunu (yapılması gereken staj günü) değişmez.
    public int IzinGunSayisi { get; set; }

    // Öğrencinin beyanı: iş yerinden staj ücreti alıyor mu? (null: henüz belirtilmedi)
    // Ücret alıyorsa her ödemenin dekontunu yükler; dekontlar KPTO'ya bildirilir.
    public bool? UcretAliyorMu { get; set; }
    public DateTime? UcretBeyanTarihi { get; set; }

    // Defterde doldurulacak toplam iş günü (staj günü + izinli günler)
    public int DefterGunSayisi => ToplamIsGunu + IzinGunSayisi;

    public BasvuruDurumu Durum { get; set; } = BasvuruDurumu.Taslak;
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;
    public DateTime? GonderimTarihi { get; set; }
    public DateTime? GuncellemeTarihi { get; set; }
    public DateTime? SonucIlanTarihi { get; set; }

    // Bölüm Esasları 8-f: komisyon öğrenciyi mülakata alır
    public DateTime? MulakatTarihi { get; set; }
    public string? MulakatYeri { get; set; }

    public string? IptalNedeni { get; set; }
    public DateTime? IptalTarihi { get; set; }

    // SGK işe giriş / işten ayrılış bildirgeleri (5510 s. Kanun 5/b: sigortayı üniversite yapar).
    // KPTO personeli E-Bildirge'den bildirgeyi verdikten sonra buraya işler.
    public DateOnly? SgkGirisTarihi { get; set; }       // sigorta başlangıcı
    public DateTime? SgkGirisKayitTarihi { get; set; }
    public int? SgkGirisYapanKullaniciID { get; set; }
    public string? SgkBelgeNo { get; set; }             // e-Devlet / E-Bildirge belge barkodu ya da numarası
    public DateOnly? SgkCikisTarihi { get; set; }       // sigorta bitişi (işten ayrılış)
    public DateTime? SgkCikisKayitTarihi { get; set; }
    public int? SgkCikisYapanKullaniciID { get; set; }

    // KPTO'nun yalnızca sigorta bitişine eklediği gün. Staj tarihlerini, iş gününü ve defteri ETKİLEMEZ;
    // sigorta bitişi = BitisTarihi + SgkEkGun (staj izinle uzarsa sigorta da birlikte uzar).
    public int SgkEkGun { get; set; }
    public string? SgkEkGunNedeni { get; set; }

    // KPTO'nun sigorta girişini komisyona gönderdiği Excel listesi (null: henüz gönderilmedi)
    public int? SgkListesiID { get; set; }

    public Ogrenci Ogrenci { get; set; } = null!;
    public Firma Firma { get; set; } = null!;
    public IsyeriSorumlusu? Sorumlu { get; set; }
    public AkademikDonem Donem { get; set; } = null!;
    public Kullanici? SgkGirisYapan { get; set; }
    public Kullanici? SgkCikisYapan { get; set; }
    public SgkListesi? SgkListesi { get; set; }

    public ICollection<StajEvraki> Evraklar { get; set; } = new List<StajEvraki>();
    public ICollection<StajDefteriGunu> DefterGunleri { get; set; } = new List<StajDefteriGunu>();
    public IsyeriDegerlendirmesi? IsyeriDegerlendirmesi { get; set; }
    // Öğrencinin iş yerini puanladığı anket (iş yeri göremez)
    public IsyeriAnketi? IsyeriAnketi { get; set; }
    public ICollection<KomisyonKarari> Kararlar { get; set; } = new List<KomisyonKarari>();
    public ICollection<Itiraz> Itirazlar { get; set; } = new List<Itiraz>();
    public ICollection<BasvuruDuzenlemesi> Duzenlemeler { get; set; } = new List<BasvuruDuzenlemesi>();
    public ICollection<StajIzni> Izinler { get; set; } = new List<StajIzni>();
}

// Öğrencinin başvuruyu komisyona gönderdikten sonra yaptığı düzenlemeler. Komisyon ve KPTO
// hangi bilginin ne zaman, neyden neye değiştiğini görür.
public class BasvuruDuzenlemesi
{
    public int DuzenlemeID { get; set; }
    public int BasvuruID { get; set; }
    public int KullaniciID { get; set; }
    public DateTime Tarih { get; set; } = DateTime.Now;

    // Düzenleme anındaki durum (ör. KPTO'ya gönderildikten sonra yapıldıysa KPTO da bilgilendirilir)
    public BasvuruDurumu Durum { get; set; }

    // Her satır bir değişiklik: "Başlangıç tarihi: 01.07.2027 → 08.07.2027"
    public string Degisiklikler { get; set; } = null!;

    public StajBasvurusu Basvuru { get; set; } = null!;
    public Kullanici Kullanici { get; set; } = null!;
}

// Staj sırasında alınan hastalık/mazeret izni. Öğrencinin talebi önce staj komisyonuna gider; komisyon izin
// sebebini geçerli bulursa izinli iş günleri stajın sonuna eklenir, iş yeri sorumlusuna ve (sigorta bitişi
// değiştiği için) KPTO'ya bildirilir. Reddedilen izin stajı etkilemez.
// Bekleyen talepte Eski/YeniBitisTarihi tahminidir; onay anında yeniden hesaplanır.
public class StajIzni
{
    public int IzinID { get; set; }
    public int BasvuruID { get; set; }
    public IzinTuru Tur { get; set; }
    public DateOnly BaslangicTarihi { get; set; }
    public int GunSayisi { get; set; }
    public string Aciklama { get; set; } = null!;
    public DateOnly EskiBitisTarihi { get; set; }
    public DateOnly YeniBitisTarihi { get; set; }
    public DateTime KayitTarihi { get; set; } = DateTime.Now;
    public int KaydedenKullaniciID { get; set; }

    // Resmi tatil kayıtları komisyon onayı gerektirmez; öğrenci talepleri Bekliyor ile oluşturulur
    public IzinDurumu Durum { get; set; } = IzinDurumu.Onaylandi;
    public int? KararVerenKullaniciID { get; set; }
    public DateTime? KararTarihi { get; set; }
    public string? KararNotu { get; set; }

    public StajBasvurusu Basvuru { get; set; } = null!;
    public Kullanici KaydedenKullanici { get; set; } = null!;
    public Kullanici? KararVerenKullanici { get; set; }
}
