using System.ComponentModel.DataAnnotations;

namespace StajOtomasyonu.Web.Models.Enums;

// Not: Enum'lar veritabanında okunabilir olması için metin (nvarchar) olarak saklanır.

// Bölümde ayrı bir sekreter rolü yoktur; yönetim işlemlerini (dönem, kullanıcı, firma, duyuru vb.) staj komisyonu yapar.
public enum Rol
{
    [Display(Name = "Öğrenci")] Ogrenci,
    [Display(Name = "Komisyon Üyesi")] Komisyon,
    [Display(Name = "İşyeri Sorumlusu")] IsyeriSorumlusu,
    // Stajyerlerin sigorta (SGK işe giriş / işten ayrılış) işlemlerini ve staj ücreti dekontlarını takip eden KPTO personeli
    [Display(Name = "KPTO Personeli")] Kpto,
    // Tüm sistemi salt okunur izler: stajlar, SGK, firmalar, komisyon ve işyeri sorumluları, başarı raporları
    [Display(Name = "Bölüm Başkanı")] BolumBaskani
}

public enum KomisyonGorevi
{
    [Display(Name = "Başkan")] Baskan,
    [Display(Name = "Üye")] Uye
}

// Form-5 3/II: Stajların yapılabileceği yerler
public enum FaaliyetAlani
{
    [Display(Name = "Makine ve Ekipman İmalatı")] MakineImalati,
    [Display(Name = "Döküm ve Isıl İşlem")] DokumIsilIslem,
    [Display(Name = "Talaşlı İmalat")] TalasliImalat,
    [Display(Name = "Kalıp, Pres ve Plastik Şekillendirme")] KalipSekillendirme,
    [Display(Name = "Kaynak ve Çelik Konstrüksiyon")] KaynakKonstruksiyon,
    [Display(Name = "Otomotiv ve Yan Sanayi")] Otomotiv,
    [Display(Name = "Enerji, Isıtma-Soğutma ve Tesisat")] EnerjiTesisat,
    [Display(Name = "Tasarım ve Mühendislik Hizmetleri")] TasarimMuhendislik,
    [Display(Name = "Diğer Sanayi / Hizmet Kuruluşu (Organizasyon Stajı)")] DigerSanayi
}

public enum FirmaOnayDurumu
{
    [Display(Name = "İncelenmedi")] Beklemede,
    [Display(Name = "Uygun")] Uygun,
    [Display(Name = "Uygun Değil")] UygunDegil
}

// SSS Soru 8: Sorumlu kişinin mezun olması gereken bölümler
public enum MezuniyetBolumu
{
    // Staj "Mühendis/Teknik Öğretmen" gözetiminde yapılır (Bölüm Staj Yönergesi)
    [Display(Name = "Makine Mühendisliği")] MakineMuhendisligi,
    [Display(Name = "İmalat Mühendisliği")] ImalatMuhendisligi,
    [Display(Name = "Otomotiv Mühendisliği")] OtomotivMuhendisligi,
    [Display(Name = "Mekatronik Mühendisliği")] MekatronikMuhendisligi,
    [Display(Name = "Metalurji ve Malzeme Mühendisliği")] MetalurjiMalzemeMuhendisligi,
    [Display(Name = "Enerji Sistemleri Mühendisliği")] EnerjiSistemleriMuhendisligi,
    [Display(Name = "Makine Öğretmenliği (Teknik Öğretmen)")] MakineOgretmenligi
}

public enum DonemTipi
{
    [Display(Name = "Yaz")] Yaz,
    [Display(Name = "Güz")] Guz,
    [Display(Name = "Bahar")] Bahar
}

public enum StajAsamasi
{
    // Makine Mühendisliği Bölüm Staj Yönergesi: Staj 1 Üretim Stajı (2. sınıftan), Staj 2 Organizasyon Stajı (3. sınıftan)
    [Display(Name = "Staj 1 (Üretim Stajı)")] Staj1,
    [Display(Name = "Staj 2 (Organizasyon Stajı)")] Staj2
}

public enum StajTuru
{
    [Display(Name = "Zorunlu")] Zorunlu,
    [Display(Name = "Gönüllü")] IstegeBagli
}

// Öğrenci Beyan ve Taahhütnamesi (SPAS ile birlikte): öğrencinin genel sağlık sigortası (GSS) durumu.
// KPTO, SGK işe giriş bildirgesini bu beyana göre verir.
public enum SigortaBeyani
{
    [Display(Name = "Aile üzerinden GSS var · İş ve kaza sigortası")] AiledenGssVar,
    [Display(Name = "Aile üzerinden GSS yok · Genel sigorta")] AiledenGssYok,
    [Display(Name = "Çalıştığı için GSS var · İş ve kaza sigortası")] CalistigiIcinGssVar
}

// Firma havuzundaki ilana yapılan başvurunun durumu (ilan sahibi firma karar verir)
public enum IlanBasvuruDurumu
{
    [Display(Name = "Değerlendiriliyor")] Bekliyor,
    [Display(Name = "Kabul Edildi")] KabulEdildi,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "Geri Çekildi")] GeriCekildi
}

// Rehber 6: Yaz tatili / ders dönemi staj aralığı
public enum StajDonemiTipi
{
    [Display(Name = "Yaz Tatili")] YazTatili,
    [Display(Name = "Ders Dönemi")] DersDonemi
}

// Staj Akış Diyagramı'ndaki adımların sistemdeki karşılığı
public enum BasvuruDurumu
{
    [Display(Name = "Taslak")] Taslak,
    [Display(Name = "Gönderildi")] Gonderildi,
    [Display(Name = "Evrak Eksik")] EvrakEksik,
    // Komisyon onayıyla başvuru, sigorta girişi için KPTO'ya gönderilir
    [Display(Name = "KPTO'ya Gönderildi")] KomisyonOnayladi,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "Staj Devam Ediyor")] DevamEdiyor,
    [Display(Name = "Rapor Teslim Edildi")] RaporTeslimEdildi,
    [Display(Name = "Değerlendirmede")] Degerlendirmede,
    [Display(Name = "Düzeltme İstendi")] DuzeltmeIstendi,
    [Display(Name = "Başarılı")] Basarili,
    [Display(Name = "Başarısız")] Basarisiz,
    [Display(Name = "İptal Edildi")] IptalEdildi
}

public enum EvrakDurumu
{
    [Display(Name = "İnceleniyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Reddedildi")] Reddedildi
}

// Form 3 (Staj Devam Formu) karşılığı
public enum DevamDurumu
{
    [Display(Name = "Geldi")] Geldi,
    [Display(Name = "İzinli")] Izinli,
    [Display(Name = "Raporlu")] Raporlu,
    [Display(Name = "Gelmedi")] Gelmedi
}

// Staj sırasında alınan izin; izinli iş günleri stajın sonuna eklenir
public enum IzinTuru
{
    [Display(Name = "Hastalık (sağlık raporu)")] Hastalik,
    [Display(Name = "Mazeret İzni")] Mazeret,
    // Staj aralığına sonradan eklenen resmi tatil: o gün staj yapılmaz, staj bir iş günü uzar (komisyon tatil eklediğinde otomatik)
    [Display(Name = "Resmi Tatil")] ResmiTatil
}

// Öğrencinin izin talebi önce staj komisyonuna gider; komisyon geçerli bulursa staj uzatılır ve KPTO'ya iletilir
public enum IzinDurumu
{
    [Display(Name = "Komisyon Onayı Bekliyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Reddedildi")] Reddedildi
}

public enum GunOnayDurumu
{
    [Display(Name = "Onay Bekliyor")] Bekliyor,
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Düzeltme İstendi")] DuzeltmeIstendi
}

public enum IsyeriSonucu
{
    [Display(Name = "Başarılı")] Basarili,
    [Display(Name = "Başarısız")] Basarisiz
}

public enum KararAsamasi
{
    [Display(Name = "Başvuru Onayı")] BasvuruOnayi,
    [Display(Name = "Final Değerlendirme")] FinalDegerlendirme,
    [Display(Name = "İtiraz Sonucu")] ItirazSonucu
}

public enum KararSonucu
{
    [Display(Name = "Onaylandı")] Onaylandi,
    [Display(Name = "Evrak Eksik")] EvrakEksik,
    [Display(Name = "Reddedildi")] Reddedildi,
    [Display(Name = "Başarılı")] Basarili,
    [Display(Name = "Başarısız")] Basarisiz,
    [Display(Name = "Düzeltme İstendi")] DuzeltmeIstendi,
    [Display(Name = "İtiraz Kabul")] ItirazKabul,
    [Display(Name = "İtiraz Red")] ItirazRed
}

public enum ImzaBelgeTuru
{
    [Display(Name = "Staj Defteri Günü")] DefterGunu,
    [Display(Name = "Staj Değerlendirme Formu (Form 4)")] IsyeriDegerlendirmesi
}

public enum BelgeKategorisi
{
    [Display(Name = "Yönerge ve Rehberler")] Yonerge,
    [Display(Name = "Formlar")] Form,
    [Display(Name = "Rapor Şablonları")] Sablon
}

public enum ItirazDurumu
{
    [Display(Name = "İnceleniyor")] Bekliyor,
    [Display(Name = "Kabul Edildi")] KabulEdildi,
    [Display(Name = "Reddedildi")] Reddedildi
}
