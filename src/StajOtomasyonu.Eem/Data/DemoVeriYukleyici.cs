using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// ELEKTRİK-ELEKTRONİK MÜHENDİSLİĞİ: veritabanı boşsa sunum için örnek kullanıcı, firma, başvuru ve evrakları ekler.
// Komisyon üyeleri bölümün gerçek staj komisyonudur (adları bölüm web sayfasından); e-posta adresleri gerçek değildir.
// Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. Tüm demo hesapların şifresi: Staj123!
//
// Takvim, bölümün 2026 staj sürecine göre kuruldu: Form-2 + SPAS son tarihi 1 Haziran, sonuçlar 10 Haziran,
// yaz stajı başlangıcı 22 Haziran; staj raporu güz döneminin ikinci haftası sonuna kadar teslim edilir.
public static class DemoVeriYukleyici
{
    public const string DemoSifre = "Staj123!";

    public const string BolumBaskaniEmail = "eem.bolumbaskani@selcuk.edu.tr";
    public const string KptoEmail = "kpto@selcuk.edu.tr";
    public const string KomisyonBaskaniEmail = "komisyon.baskani@eem.example";
    public const string KomisyonUye1Email = "komisyon.uye1@eem.example";
    public const string KomisyonUye2Email = "komisyon.uye2@eem.example";

    public static async Task YukleAsync(StajDbContext db, DosyaServisi dosyalar, EImzaServisi eImza)
    {
        if (await db.Kullanicilar.AnyAsync())
            return;

        var hasher = new PasswordHasher<Kullanici>();
        Kullanici K(string email, Rol rol, string ad, string soyad, string? tel = null)
        {
            var k = new Kullanici { Email = email, Rol = rol, Ad = ad, Soyad = soyad, Telefon = tel };
            k.SifreHash = hasher.HashPassword(k, DemoSifre);
            return k;
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var tatiller = (await db.ResmiTatiller.Select(t => t.Tarih).ToListAsync()).ToHashSet();
        var tipler = await db.EvrakTipleri.ToDictionaryAsync(t => t.Kod);

        // --- Dönemler (bölüm staj süreci takvimi) ---
        var yaz2026 = new AkademikDonem
        {
            AkademikYil = "2025-2026", DonemTipi = DonemTipi.Yaz,
            BaslangicTarihi = new(2026, 6, 22), BitisTarihi = new(2026, 9, 18),
            BasvuruSonTarihi = new(2026, 6, 1), EvrakSonTarihi = new(2026, 6, 10), RaporSonTarihi = new(2026, 10, 2), AktifMi = false
        };
        // Ders döneminde staj: devam zorunlu dersi kalmamış 4. sınıf öğrencileri (Yönerge 5-e)
        var guz2026 = new AkademikDonem
        {
            AkademikYil = "2026-2027", DonemTipi = DonemTipi.Guz,
            BaslangicTarihi = new(2026, 9, 21), BitisTarihi = new(2027, 1, 22),
            BasvuruSonTarihi = new(2026, 12, 18), EvrakSonTarihi = new(2026, 12, 25), RaporSonTarihi = new(2027, 2, 26), AktifMi = true
        };
        var yaz2027 = new AkademikDonem
        {
            AkademikYil = "2026-2027", DonemTipi = DonemTipi.Yaz,
            BaslangicTarihi = new(2027, 6, 21), BitisTarihi = new(2027, 9, 17),
            BasvuruSonTarihi = new(2027, 6, 1), EvrakSonTarihi = new(2027, 6, 10), RaporSonTarihi = new(2027, 10, 1), AktifMi = true
        };
        db.AkademikDonemler.AddRange(yaz2026, guz2026, yaz2027);

        // --- KPTO (fakülte birimi) ve bölüm başkanlığı birim hesapları ---
        var kpto = K(KptoEmail, Rol.Kpto, "KPTO", "", "0332 223 00 10");
        db.Kullanicilar.Add(kpto);
        db.Kullanicilar.Add(K(BolumBaskaniEmail, Rol.BolumBaskani, BolumBaskaniFormViewModel.BirimAdi, "", "0332 223 00 02"));

        // --- Bölüm Staj Komisyonu (EEM web sayfası, Staj Komisyonu bölümü) ---
        var baskan = new KomisyonUyesi { Kullanici = K(KomisyonBaskaniEmail, Rol.Komisyon, "Mehmet Akif", "ŞAHMAN"), Unvan = "Doç. Dr.", Gorev = KomisyonGorevi.Baskan };
        var uye1 = new KomisyonUyesi { Kullanici = K(KomisyonUye1Email, Rol.Komisyon, "Osman", "ÖZER"), Unvan = "Dr. Öğr. Üyesi", Gorev = KomisyonGorevi.Uye };
        var uye2 = new KomisyonUyesi { Kullanici = K(KomisyonUye2Email, Rol.Komisyon, "Enes", "YÜCEL"), Unvan = "Öğr. Gör. Dr.", Gorev = KomisyonGorevi.Uye };
        db.KomisyonUyeleri.AddRange(baskan, uye1, uye2);

        // --- Firmalar (kurgusal) ---
        var mevlanaEnerji = new Firma
        {
            FirmaAdi = "Mevlana Enerji ve Otomasyon A.Ş.", FaaliyetAlani = FaaliyetAlani.OtomasyonKontrol, Sektor = "Endüstriyel Otomasyon ve Pano İmalatı",
            Adres = "Konya Organize Sanayi Bölgesi, Selçuklu", Sehir = "Konya", Telefon = "0332 111 21 21", Eposta = "ik@mevlanaenerji.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Otomasyon ve elektrik pano birimleri var; sorumlu mühendisler elektrik-elektronik mühendisi."
        };
        var anadoluElektronik = new Firma
        {
            FirmaAdi = "Anadolu Elektronik Sistemleri A.Ş.", FaaliyetAlani = FaaliyetAlani.Elektronik, Sektor = "Savunma Elektroniği ve Gömülü Sistemler",
            Adres = "ODTÜ Teknokent, Çankaya", Sehir = "Ankara", Telefon = "0312 222 32 32", Eposta = "staj@anadoluelektronik.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Ar-Ge elektronik tasarım ile test ve kalite birimleri var."
        };
        var egeHaberlesme = new Firma
        {
            FirmaAdi = "Ege Haberleşme Teknolojileri Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.Haberlesme, Sektor = "Telekomünikasyon Altyapısı",
            Adres = "İzmir Teknoloji Geliştirme Bölgesi, Urla", Sehir = "İzmir", Telefon = "0232 333 43 43", Eposta = "info@egehaberlesme.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var marmaraGuc = new Firma
        {
            FirmaAdi = "Marmara Güç Elektroniği A.Ş.", FaaliyetAlani = FaaliyetAlani.ElektrikEnerji, Sektor = "Güç Elektroniği ve Yenilenebilir Enerji",
            Adres = "Gebze Organize Sanayi Bölgesi", Sehir = "Kocaeli", Telefon = "0262 444 54 54", Eposta = "kariyer@marmaraguc.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var karatayElektrik = new Firma
        {
            FirmaAdi = "Karatay Elektrik Taahhüt Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.ElektrikEnerji, Sektor = "Elektrik Tesisatı ve Taahhüt",
            Adres = "Fevzi Çakmak Mah., Karatay", Sehir = "Konya", Telefon = "0332 555 65 65", Eposta = "iletisim@karatayelektrik.example",
            OnayDurumu = FirmaOnayDurumu.Beklemede // komisyonun firma uygunluk kararını sunumda göstermek için
        };
        var suTeknik = new Firma
        {
            FirmaAdi = "Selçuk Üniversitesi Yapı İşleri ve Teknik Daire Başkanlığı", FaaliyetAlani = FaaliyetAlani.ElektrikBirimi, Sektor = "Kampüs Elektrik Şebekesi ve Trafo Merkezleri",
            Adres = "Alaeddin Keykubat Yerleşkesi, Selçuklu", Sehir = "Konya", UniversiteKurumuMu = true,
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Üniversite kurumu: stajlardan yalnızca biri burada yapılabilir (Yönerge 7-b)."
        };
        db.Firmalar.AddRange(mevlanaEnerji, anadoluElektronik, egeHaberlesme, marmaraGuc, karatayElektrik, suTeknik);

        // --- İşyeri sorumluları (kurgusal) ---
        var muh1 = new IsyeriSorumlusu { Kullanici = K("muhendis@mevlanaenerji.example", Rol.IsyeriSorumlusu, "Kemal", "Aksoy", "0532 000 10 01"), Firma = mevlanaEnerji, Unvan = "Otomasyon Şefi", MezuniyetBolumu = MezuniyetBolumu.ElektrikElektronikMuhendisligi, MezunUniversite = "Selçuk Üniversitesi", MezuniyetYili = 2012 };
        var muh2 = new IsyeriSorumlusu { Kullanici = K("muhendis@anadoluelektronik.example", Rol.IsyeriSorumlusu, "Seda", "Yılmaz", "0532 000 10 02"), Firma = anadoluElektronik, Unvan = "Kıdemli Donanım Tasarım Mühendisi", MezuniyetBolumu = MezuniyetBolumu.ElektronikHaberlesmeMuhendisligi, MezunUniversite = "İstanbul Teknik Üniversitesi", MezuniyetYili = 2016 };
        var muh3 = new IsyeriSorumlusu { Kullanici = K("muhendis@egehaberlesme.example", Rol.IsyeriSorumlusu, "Burcu", "Şen", "0532 000 10 03"), Firma = egeHaberlesme, Unvan = "Saha Operasyon Mühendisi", MezuniyetBolumu = MezuniyetBolumu.ElektrikElektronikMuhendisligi, MezunUniversite = "Dokuz Eylül Üniversitesi", MezuniyetYili = 2018 };
        db.IsyeriSorumlulari.AddRange(muh1, muh2, muh3);

        // --- Öğrenciler (kurgusal) ---
        // E-posta adresi öğrenci numarasından üretilir (numara@ogr.selcuk.edu.tr). T.C. Kimlik No'lar gerçek değildir.
        Ogrenci O(string ad, string soyad, string no, string tcknIlk9, byte sinif, byte yariyil) =>
            new() { Kullanici = K(Dogrulama.OgrenciEpostasi(no), Rol.Ogrenci, ad, soyad, "0555 000 00 00"), OgrenciNo = no, TCKN = Dogrulama.TcknTamamla(tcknIlk9), Sinif = sinif, TamamlananYariyil = yariyil };

        var zeynep = O("Zeynep", "Arslan", "233302047", "100000017", 4, 6);
        var mert = O("Mert", "Kaya", "233302015", "100000025", 4, 6);
        var elif = O("Elif", "Çelik", "233302033", "100000033", 3, 6);
        db.Ogrenciler.AddRange(zeynep, mert, elif);

        StajBasvurusu Basvuru(Ogrenci o, Firma f, IsyeriSorumlusu? s, AkademikDonem d, StajAsamasi a, StajDonemiTipi dt,
            string departman, DateOnly baslangic, BasvuruDurumu durum)
        {
            var bitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, 20, false, tatiller);
            return new StajBasvurusu
            {
                Ogrenci = o, Firma = f, Sorumlu = s, Donem = d, StajAsamasi = a, StajTuru = StajTuru.Zorunlu, SigortaBeyani = SigortaBeyani.AiledenGssVar, StajDonemiTipi = dt,
                // Ders döneminde staj, devam zorunlu dersi kalmamış 4. sınıf öğrencisinin beyanıyla yapılır
                DevamZorunluDersYok = dt == StajDonemiTipi.DersDonemi,
                Departman = departman, BaslangicTarihi = baslangic, BitisTarihi = bitis,
                ToplamIsGunu = IsGunuHesaplayici.IsGunuSay(baslangic, bitis, false, tatiller),
                Durum = durum, OlusturmaTarihi = baslangic.AddDays(-45).ToDateTime(new TimeOnly(10, 0)),
                GonderimTarihi = baslangic.AddDays(-40).ToDateTime(new TimeOnly(10, 0))
            };
        }

        // Örnek evrak: tek sayfalık PDF üretip yükleme klasörüne yazar
        async Task Evrak(StajBasvurusu b, string kod, Kullanici yukleyen, EvrakDurumu durum, bool asilTeslim = false)
        {
            var tip = tipler[kod];
            var icerik = DemoPdf.Olustur(tip.Ad, "Selcuk Universitesi Elektrik-Elektronik Muhendisligi", $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})",
                $"Firma: {b.Firma.FirmaAdi}", $"Staj: {b.StajAsamasi} / {b.BaslangicTarihi:dd.MM.yyyy} - {b.BitisTarihi:dd.MM.yyyy}", "", "Bu belge sunum icin uretilmis ornek bir dosyadir.");
            var kayit = await dosyalar.KaydetAsync(icerik, "basvurular/demo", $"{kod.ToLowerInvariant()}-{b.Ogrenci.OgrenciNo}.pdf");
            var tarih = (b.GonderimTarihi ?? DateTime.Now).AddDays(-1);
            b.Evraklar.Add(new StajEvraki
            {
                EvrakTipi = tip, DosyaAdi = kayit.DosyaAdi, DosyaYolu = kayit.DosyaYolu, DosyaBoyutu = kayit.Boyut, IcerikTipi = kayit.IcerikTipi,
                YukleyenKullanici = yukleyen, YuklenmeTarihi = tarih, Durum = durum,
                IncelemeTarihi = durum == EvrakDurumu.Bekliyor ? null : tarih.AddDays(3),
                AsilTeslimAlindiMi = asilTeslim, AsilTeslimTarihi = asilTeslim ? tarih.AddDays(2) : null
            });
        }

        // 1) Zeynep Arslan (233302047): 2025-2026 yazında Staj 1'i Mevlana Enerji'nin otomasyon biriminde tamamladı, BAŞARILI.
        //    Staj 2 başvurusunu sunumda canlı olarak yapabilir.
        var zStaj1 = Basvuru(zeynep, mevlanaEnerji, muh1, yaz2026, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Otomasyon", new(2026, 6, 22), BasvuruDurumu.Basarili);
        zStaj1.OlusturmaTarihi = new DateTime(2026, 5, 20, 10, 0, 0);
        zStaj1.GonderimTarihi = new DateTime(2026, 5, 25, 10, 0, 0);
        zStaj1.KabulEdilenGunSayisi = 20;
        zStaj1.SonucIlanTarihi = new DateTime(2026, 10, 16, 15, 0, 0);
        zStaj1.MulakatTarihi = new DateTime(2026, 10, 8, 14, 0, 0);
        zStaj1.MulakatYeri = "Elektrik-Elektronik Mühendisliği Toplantı Salonu";
        await DefterDoldurAsync(dosyalar, zStaj1, tatiller, bugun, onayli: true);
        zStaj1.IsyeriDegerlendirmesi = new IsyeriDegerlendirmesi
        {
            Sorumlu = muh1, IseIlgiVeIstek = 5, MeslekiBilgi = 5, CalismaHizi = 4, Sorumluluk = 5, IletisimVeUyum = 4, DevamDuzeni = 5, KurumKurallarinaUyum = 5,
            DevamYeterliMi = true, GenelSonuc = IsyeriSonucu.Basarili,
            Gorus = "PLC programlama ve pano devreye alma çalışmalarında hızla sorumluluk aldı; iş güvenliği kurallarına titizlikle uydu.",
            DegerlendirmeTarihi = new DateTime(2026, 7, 20, 16, 0, 0)
        };
        zStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye1, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve Form-2 uygun.", KararTarihi = new DateTime(2026, 6, 10, 11, 0, 0) });
        zStaj1.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = KararSonucu.Basarili, KabulEdilenGun = 20, MulakatTarihi = zStaj1.MulakatTarihi, Gerekce = "Staj defteri ve mülakat başarılı.", KararTarihi = zStaj1.SonucIlanTarihi.Value });
        foreach (var kod in new[] { EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Sgk, EvrakKodlari.Rapor })
            await Evrak(zStaj1, kod, zeynep.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod is EvrakKodlari.Form2 or EvrakKodlari.Rapor);
        zStaj1.UcretAliyorMu = false;
        zStaj1.UcretBeyanTarihi = new DateTime(2026, 6, 23, 9, 0, 0);

        // 2) Mert Kaya (233302015): devam zorunlu dersi kalmadığını beyan eden 4. sınıf öğrencisi; Staj 1 ve Staj 2'yi
        //    ders döneminde ARKA ARKAYA, aynı firmada FARKLI birimlerde yapıyor. Staj 1 sürüyor (son günler sorumlu onayını
        //    bekliyor); Staj 2 komisyonca onaylandı, SGK girişi KPTO'da bekliyor. Bir günlük mazeret izni komisyon onayında.
        var mBaslangic = bugun.AddDays(-12);
        while (mBaslangic.DayOfWeek != DayOfWeek.Monday) mBaslangic = mBaslangic.AddDays(-1);
        var mStaj1 = Basvuru(mert, anadoluElektronik, muh2, guz2026, StajAsamasi.Staj1, StajDonemiTipi.DersDonemi, "Ar-Ge Elektronik Tasarım", mBaslangic, BasvuruDurumu.DevamEdiyor);
        mStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye2, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve evraklar uygun; ders programı stajla çakışmıyor.", KararTarihi = mBaslangic.AddDays(-30).ToDateTime(new TimeOnly(14, 0)) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript, EvrakKodlari.Sgk })
            await Evrak(mStaj1, kod, mert.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        // Ücretli staj: Form-16 ve dekont KPTO'ya (bölüm staj süreci)
        mStaj1.UcretAliyorMu = true;
        mStaj1.UcretBeyanTarihi = mBaslangic.AddDays(1).ToDateTime(new TimeOnly(9, 0));
        await Evrak(mStaj1, EvrakKodlari.Dekont, mert.Kullanici, EvrakDurumu.Bekliyor);
        await DefterDoldurAsync(dosyalar, mStaj1, tatiller, bugun, onayli: false);

        // Henüz gelmemiş bir iş günü için 1 günlük mazeret izni talebi (komisyonun "İzin Talepleri" sayfasında bekler)
        var izinGunu = bugun.AddDays(2);
        while (!IsGunuHesaplayici.IsGunuMu(izinGunu, false, tatiller)) izinGunu = izinGunu.AddDays(1);
        if (izinGunu <= mStaj1.BitisTarihi)
            mStaj1.Izinler.Add(new StajIzni
            {
                Tur = IzinTuru.Mazeret, BaslangicTarihi = izinGunu, GunSayisi = 1, Durum = IzinDurumu.Bekliyor,
                Aciklama = "Bölümdeki bitirme projesi ara sunumuna katılmam gerekiyor; işyeri sorumlum bilgilendirildi.",
                EskiBitisTarihi = mStaj1.BitisTarihi, YeniBitisTarihi = IzinKurallari.YeniBitisTarihi(mStaj1, 1, tatiller),
                KaydedenKullanici = mert.Kullanici, KayitTarihi = DateTime.Now.AddHours(-2)
            });

        var mStaj2Baslangic = mStaj1.BitisTarihi.AddDays(1);
        while (!IsGunuHesaplayici.IsGunuMu(mStaj2Baslangic, false, tatiller)) mStaj2Baslangic = mStaj2Baslangic.AddDays(1);
        var mStaj2 = Basvuru(mert, anadoluElektronik, muh2, guz2026, StajAsamasi.Staj2, StajDonemiTipi.DersDonemi, "Test ve Kalite", mStaj2Baslangic, BasvuruDurumu.KomisyonOnayladi);
        mStaj2.OlusturmaTarihi = mBaslangic.AddDays(-10).ToDateTime(new TimeOnly(10, 0));
        mStaj2.GonderimTarihi = mBaslangic.AddDays(-9).ToDateTime(new TimeOnly(10, 0));
        mStaj2.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj 1 ile arka arkaya; aynı firmada farklı birim (Test ve Kalite).", KararTarihi = DateTime.Now.AddDays(-3) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript })
            await Evrak(mStaj2, kod, mert.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        mStaj2.Duzenlemeler.Add(new BasvuruDuzenlemesi
        {
            Kullanici = mert.Kullanici, Durum = BasvuruDurumu.KomisyonOnayladi, Tarih = DateTime.Now.AddDays(-1),
            Degisiklikler = "Departman: Kalite Kontrol → Test ve Kalite"
        });

        // 3) Elif Çelik (233302033): 2026-2027 yazı için Staj 1 başvurusunu gönderdi; komisyonun incelemesini bekliyor
        var eStaj1 = Basvuru(elif, egeHaberlesme, muh3, yaz2027, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Saha Haberleşme", new(2027, 6, 21), BasvuruDurumu.Gonderildi);
        eStaj1.OlusturmaTarihi = DateTime.Now.AddDays(-4);
        eStaj1.GonderimTarihi = DateTime.Now.AddDays(-3);
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas })
            await Evrak(eStaj1, kod, elif.Kullanici, EvrakDurumu.Bekliyor);

        // SGK: Zeynep'in girişi ve çıkışı yapıldı; Mert'in Staj 1 girişi yapıldı, Staj 2 girişi bekliyor
        foreach (var b in new[] { zStaj1, mStaj1 })
        {
            b.SgkGirisTarihi = b.BaslangicTarihi;
            b.SgkGirisKayitTarihi = b.BaslangicTarihi.AddDays(-5).ToDateTime(new TimeOnly(11, 0));
            b.SgkGirisYapan = kpto;
        }
        zStaj1.SgkCikisTarihi = zStaj1.BitisTarihi;
        zStaj1.SgkCikisKayitTarihi = zStaj1.BitisTarihi.AddDays(2).ToDateTime(new TimeOnly(11, 0));
        zStaj1.SgkCikisYapan = kpto;

        db.StajBasvurulari.AddRange(zStaj1, mStaj1, mStaj2, eStaj1);

        // --- Firma havuzu: işyeri sorumlularının yayınladığı staj ilanları ---
        var plcIlani = new StajIlani
        {
            Firma = mevlanaEnerji, Sorumlu = muh1, Baslik = "PLC ve SCADA Otomasyon Stajyeri", Departman = "Otomasyon",
            FaaliyetAlani = FaaliyetAlani.OtomasyonKontrol, StajTuru = StajTuru.Zorunlu, Kontenjan = 3, BaslangicTarihi = new(2027, 6, 21), SonBasvuruTarihi = new(2027, 5, 15),
            IletisimEposta = "ik@mevlanaenerji.example", OlusturmaTarihi = DateTime.Now.AddDays(-6),
            Aciklama = "Siemens PLC programlama, HMI/SCADA ekran tasarımı ve pano devreye alma çalışmaları. Lojik devreler ve temel elektrik bilgisi beklenir."
        };
        db.StajIlanlari.AddRange(
            plcIlani,
            new StajIlani
            {
                Firma = anadoluElektronik, Sorumlu = muh2, Baslik = "Gömülü Donanım ve PCB Tasarım Stajyeri", Departman = "Ar-Ge Elektronik Tasarım",
                FaaliyetAlani = FaaliyetAlani.Elektronik, StajTuru = StajTuru.Zorunlu, Kontenjan = 2, SonBasvuruTarihi = new(2027, 4, 30),
                IletisimEposta = "staj@anadoluelektronik.example", OlusturmaTarihi = DateTime.Now.AddDays(-3),
                Aciklama = "Mikrodenetleyici tabanlı kart tasarımı, şematik/PCB çizimi ve laboratuvar ölçümleri. Elektronik devreler dersini almış olmak gerekir."
            });

        // Zeynep, Staj 2 için Mevlana Enerji'nin PLC ilanına başvurdu; Kemal Aksoy'un kararını bekliyor
        db.IlanBasvurulari.Add(new IlanBasvurusu
        {
            Ilan = plcIlani, Ogrenci = zeynep, BasvuruTarihi = DateTime.Now.AddHours(-20),
            Not = "Staj 1'imi aynı firmada pano imalatında yaptım; Staj 2'mi farklı bir birimde, otomasyon yazılımı tarafında yapmak istiyorum."
        });

        // --- Bildirimler (sunumda zil ikonunda görünsün) ---
        db.Bildirimler.AddRange(
            new Bildirim { Kullanici = muh1.Kullanici, Baslik = "Staj ilanınıza yeni başvuru", Mesaj = "Zeynep Arslan (4. sınıf) \"PLC ve SCADA Otomasyon Stajyeri\" ilanınıza başvurdu. Başvuruyu inceleyip kabul ya da ret veriniz.", Link = "/Sorumlu/Ilanlar", Tarih = DateTime.Now.AddHours(-20) },
            new Bildirim { Kullanici = muh2.Kullanici, Baslik = "Defter günleri onayınızı bekliyor", Mesaj = "Mert Kaya – Staj 1 defterinde onay bekleyen günler var.", Link = "/Sorumlu/Defter", Tarih = DateTime.Now.AddHours(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "KPTO'ya yeni başvuru: SGK işe giriş yapılacak", Mesaj = $"Mert Kaya (233302015) – Staj 2 başlangıcı {mStaj2Baslangic:dd.MM.yyyy}, Anadolu Elektronik Sistemleri A.Ş.", Link = "/Kpto/Panel", Tarih = DateTime.Now.AddDays(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "Yeni staj ücreti dekontu", Mesaj = "Mert Kaya – Staj 1 için dekont yükledi (Form-16 ile).", Link = "/Kpto/Panel/Dekontlar", Tarih = DateTime.Now.AddHours(-5) },
            new Bildirim { Kullanici = mert.Kullanici, Baslik = "Staj başvurunuz onaylandı", Mesaj = "Staj 2 – Anadolu Elektronik Sistemleri A.Ş. başvurunuz komisyon tarafından onaylandı. Başvurunuz sigorta (SGK) girişi için KPTO'ya gönderildi.", Link = "/Ogrenci/Basvuru", Tarih = DateTime.Now.AddDays(-3) });
        foreach (var uye in new[] { baskan, uye1, uye2 })
        {
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni izin talebi", Mesaj = "Mert Kaya (233302015) – Staj 1, Anadolu Elektronik Sistemleri A.Ş.: Mazeret İzni, 1 iş günü.", Link = "/Komisyon/Izinler", Tarih = DateTime.Now.AddHours(-2) });
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni staj başvurusu", Mesaj = "Elif Çelik (233302033) – Staj 1, Ege Haberleşme Teknolojileri Ltd. Şti. başvurusunu gönderdi.", Link = "/Komisyon/Basvurular", Tarih = DateTime.Now.AddDays(-3) });
        }

        // --- Duyurular (bölümün staj süreci duyuruları) ---
        var duyuran = baskan.Kullanici;
        db.Duyurular.AddRange(
            new Duyuru { Baslik = "2026-2027 Yaz Stajı Başvuruları", Icerik = "Staj Kabul Formu (Form-2) eksiksiz doldurulup (fotoğraflı) e-Devlet'ten alınan SPAS müstehaklık belgesiyle birlikte en geç 1 Haziran 2027 tarihine kadar sisteme yüklenmelidir. Başvuru sonuçları 10 Haziran 2027'de açıklanır; yaz stajı 21 Haziran 2027'de başlar.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-5) },
            new Duyuru { Baslik = "Staj Bilgilendirme Toplantısı", Icerik = "Staj 1 ve Staj 2 yapacak öğrencilerimiz için staj bilgilendirme toplantısı Nisan ayında yapılır. Toplantıdan önce Fakülte Staj Uygulama Yönergesi'ni okuyunuz.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-8) },
            new Duyuru { Baslik = "Staj Defteri Artık Sistem Üzerinden", Icerik = "Staj defteri stajın ilk gününden itibaren her gün sisteme yazılır ve o günün rapor sayfası PDF olarak yüklenir; işyeri sorumlusu günleri sistemden onaylar. Devam takibi (Form-3) de defter onaylarıyla yapılır; staj defterinin bölüm sekreterliğine elden teslimi gerekmez.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-2) },
            new Duyuru { Baslik = "Ücretli Stajlarda Form-16", Icerik = "Staj sürecinde ücret ödeyen firmaların devlet katkısı alabilmesi için Form-16 doldurulmalı ve öğrenci adına açılmış banka hesabına yapılan ödemenin dekontu ile birlikte sisteme \"Staj Ücreti Dekontu\" olarak yüklenmelidir; KPTO kontrol eder.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-1) },
            new Duyuru { Baslik = "Staj Komisyonu Görüşme Saatleri", Icerik = "Normal öğretim öğrencileri Perşembe, ikinci öğretim öğrencileri Cuma günleri saat 15:00'e kadar staj komisyonu ile görüşebilir.", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 9, 21, 9, 0, 0) },
            new Duyuru { Baslik = "2025-2026 Yaz Stajı Sonuçları Açıklandı", Icerik = "Değerlendirmesi tamamlanan stajların sonuçları öğrenci panelinde görüntülenebilir. Sonuçlara ilandan itibaren 1 hafta içinde itiraz edilebilir (Yönerge 10-11).", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 10, 16, 15, 0, 0) });

        await db.SaveChangesAsync();

        // Onaylanmış defter günleri ve Form 4'ler, sorumlunun onay tarihiyle e-imzalanır
        var onayliGunler = await db.StajDefteriGunleri.Include(g => g.Basvuru).ThenInclude(b => b.Sorumlu)
            .Where(g => g.SorumluOnayi == GunOnayDurumu.Onaylandi).ToListAsync();
        foreach (var g in onayliGunler)
        {
            var s = g.Basvuru.Sorumlu!;
            g.Imza = eImza.Imzala(ImzaBelgeTuru.DefterGunu, g.GunID, s.SorumluID, s.KullaniciID, eImza.DefterGunuOzeti(g), "127.0.0.1", "Demo verisi", g.OnayTarihi);
            g.OnayTarihi = g.Imza.ImzaTarihi;
        }
        foreach (var d in await db.IsyeriDegerlendirmeleri.Include(x => x.Sorumlu).ToListAsync())
            d.Imza = eImza.Imzala(ImzaBelgeTuru.IsyeriDegerlendirmesi, d.DegerlendirmeID, d.SorumluID, d.Sorumlu.KullaniciID, EImzaServisi.Form4Ozeti(d), "127.0.0.1", "Demo verisi", d.DegerlendirmeTarihi);
        await db.SaveChangesAsync();
    }

    // Örnek staj defteri günleri (rapor örneği sayfasında da kullanılır)
    internal static readonly (string Konu, string Detay)[] OrnekGunler =
    [
        ("İşyeri tanıtımı ve iş sağlığı-güvenliği eğitimi", "Firmanın organizasyon yapısı, üretim birimleri ve sorumlu mühendislerle tanıştım. Elektrik işlerinde iş güvenliği, kilitleme-etiketleme (LOTO) prosedürü ve kişisel koruyucu donanım kullanımı anlatıldı; İSG eğitim formunu imzaladım."),
        ("Tesisin elektrik tek hat şemasının incelenmesi", "Orta gerilim giriş hücresinden alçak gerilim dağıtım panolarına kadar tesisin tek hat şemasını inceledim. Trafo, ana dağıtım panosu ve tali panoların koruma elemanlarını şema üzerinde işaretleyerek sahada yerlerini gördüm."),
        ("Alçak gerilim pano montajı", "Bir motor kontrol panosunun montajında görev aldım. Kontaktör, termik röle ve sigortaların raya montajını, kablo kesitlerinin akıma göre seçimini ve kablo etiketleme kurallarını öğrendim."),
        ("Kumanda devreleri ve yıldız-üçgen yol verme", "Asenkron motor için yıldız-üçgen yol verme kumanda devresini şemadan okuyup panoda kablolamasını yaptım. Zaman rölesinin ayarlanmasını ve devrenin enerjisiz-enerjili testlerini sorumlu mühendisle birlikte gerçekleştirdim."),
        ("PLC donanımı ve giriş-çıkış listesi", "Tesisteki PLC'nin CPU, dijital ve analog giriş-çıkış modüllerini inceledim. Bir makinenin giriş-çıkış (I/O) listesini hazırlayarak sensör ve aktüatörlerin hangi kanallara bağlandığını belgeledim."),
        ("PLC programlama (ladder)", "Konveyör hattı için merdiven diyagramı (ladder) ile başlat-durdur, acil stop ve sayıcı fonksiyonlarını içeren bir program yazdım. Programı simülatörde test edip sorumlu mühendisime sundum."),
        ("HMI ekran tasarımı", "Operatör panelinde motor durumlarını, alarm listesini ve üretim sayacını gösteren ekranlar tasarladım. PLC etiketleri ile HMI nesnelerini eşleştirip ekran geçişlerini test ettim."),
        ("Frekans konvertörü (sürücü) parametreleri", "Bir pompa motorunu süren frekans konvertörünün motor etiket değerlerini, rampa sürelerini ve hız referansını parametre olarak girdim. Sürücünün hata kodlarını ve koruma fonksiyonlarını inceledim."),
        ("Reaktif güç kompanzasyonu", "Kompanzasyon panosunda reaktif güç kontrol rölesi, kondansatör kademeleri ve harmonik filtre reaktörlerini inceledim. Aylık endüktif/kapasitif oranların fatura üzerindeki etkisini hesapladım."),
        ("Topraklama ve izolasyon ölçümleri", "Topraklama direnci ölçüm cihazıyla tesis topraklamasını, megger ile motor sargılarının izolasyon direncini ölçtüm. Sonuçları yönetmelikteki sınır değerlerle karşılaştırıp ölçüm raporuna işledim."),
        ("Termal kamera ile pano bakımı", "Planlı bakım kapsamında enerjili panolarda termal kamera ile sıcak nokta taraması yaptım. Gevşek bağlantı şüphesi olan bir klemensi raporlayıp enerjisiz durumda sıkılmasına yardım ettim."),
        ("SCADA sistemi ve veri toplama", "Tesisin SCADA yazılımında enerji analizörlerinden gelen akım, gerilim ve güç verilerinin nasıl toplandığını inceledim. Bir hat için günlük enerji tüketim raporu şablonu hazırladım."),
        ("Endüstriyel haberleşme protokolleri", "PLC ile sürücüler ve enerji analizörleri arasındaki Modbus RTU/TCP ve Profinet bağlantılarını inceledim. Haberleşme adreslerini ve kablo yapısını belgeleyerek bir haberleşme hatasının kaynağını bulmaya yardım ettim."),
        ("Sensörler ve ölçüm sistemleri", "Endüktif, kapasitif ve fotoelektrik sensörlerin çalışma prensiplerini ve bağlantılarını inceledim. 4-20 mA basınç transmitterinin PLC analog girişinde ölçeklendirmesini yaptım."),
        ("Elektronik kart arıza analizi", "Arızalı bir kontrol kartında multimetre ve osiloskopla besleme gerilimlerini ve sinyalleri ölçtüm. Arızalı regülatör entegresini tespit edip değiştirildikten sonra kartın testini yaptım."),
        ("Elektrik projesi çizimi", "Yeni kurulacak bir makine için kuvvet ve kumanda devre şemalarını proje çizim programında çizdim. Malzeme listesini çıkarıp kablo kesit ve gerilim düşümü hesaplarını kontrol ettim."),
        ("Yenilenebilir enerji (GES) sisteminin incelenmesi", "Tesisin çatı tipi güneş enerji santralinde panel dizileri, inverterler ve koruma ekipmanlarını inceledim. İnverter izleme ekranından günlük üretim verilerini alıp verim hesabı yaptım."),
        ("Devreye alma ve fonksiyon testleri", "Montajı tamamlanan motor kontrol panosunun devreye alma testlerine katıldım. Faz sırası, motor dönüş yönü, termik koruma ve acil stop devresinin fonksiyon testlerini kontrol listesine işledim."),
        ("Teknik dokümantasyon", "Staj boyunca çalıştığım pano ve otomasyon projeleri için devreye alma raporu, I/O listesi ve bakım talimatı hazırladım. Dokümanları firmanın şablonlarına uygun şekilde düzenledim."),
        ("Staj değerlendirmesi ve sunum", "Staj süresince yaptığım çalışmaları sorumlu mühendisime ve ekibe sundum. Geliştirmem gereken konular hakkında geri bildirim aldım ve staj değerlendirme görüşmesini tamamladık."),
    ];

    private static async Task DefterDoldurAsync(DosyaServisi dosyalar, StajBasvurusu b, ISet<DateOnly> tatiller, DateOnly bugun, bool onayli, int[]? gelmedigiGunler = null)
    {
        var gunNo = 0;
        foreach (var tarih in IsGunuHesaplayici.IsGunleri(b.BaslangicTarihi, b.BitisTarihi, b.CumartesiDahilMi, tatiller))
        {
            if (tarih > bugun) break;
            var (konu, detay) = OrnekGunler[gunNo % OrnekGunler.Length];
            gunNo++;
            var gelmedi = gelmedigiGunler?.Contains(gunNo) == true;
            // Devam eden stajda son üç gün henüz onaylanmamış görünsün
            var onayBekliyor = !onayli && tarih >= bugun.AddDays(-2);

            // Staja gelinen günler için Rapor Sayfası şablonuyla hazırlanmış (örnek) sayfa dosyası
            KayitliDosya? sayfa = null;
            if (!gelmedi)
                sayfa = await dosyalar.KaydetAsync(DemoPdf.Olustur(
                    "STAJ RAPORU - Sayfa " + gunNo,
                    "T.C. Selcuk Universitesi Teknoloji Fakultesi Elektrik-Elektronik Muhendisligi Bolumu",
                    $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})   Tarih: {tarih:dd.MM.yyyy}",
                    $"Calisma konusu: {konu}", "",
                    "(Ornek rapor sayfasi - ogrenci bu sayfayi Staj Rapor Ic Sayfa sablonuyla en az bir sayfa",
                    "olacak sekilde ayrintili olarak hazirlayip PDF olarak yukler.)"),
                    $"defter/demo-{b.Ogrenci.OgrenciNo}", $"rapor-sayfasi-{gunNo:00}.pdf");

            b.DefterGunleri.Add(new StajDefteriGunu
            {
                GunNo = gunNo,
                Tarih = tarih,
                CalismaKonusu = gelmedi ? "Devamsızlık" : konu,
                Icerik = gelmedi ? "Bu gün staja katılmadım." : detay,
                DevamDurumu = gelmedi ? DevamDurumu.Gelmedi : DevamDurumu.Geldi,
                SayfaDosyaAdi = sayfa?.DosyaAdi,
                SayfaDosyaYolu = sayfa?.DosyaYolu,
                SayfaDosyaBoyutu = sayfa?.Boyut,
                SorumluOnayi = onayBekliyor ? GunOnayDurumu.Bekliyor : GunOnayDurumu.Onaylandi,
                OnayTarihi = onayBekliyor ? null : tarih.ToDateTime(new TimeOnly(17, 30)),
                OlusturmaTarihi = tarih.ToDateTime(new TimeOnly(17, 0))
            });
        }
    }
}
