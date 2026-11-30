using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// MEKATRONİK MÜHENDİSLİĞİ: veritabanı boşsa sunum için örnek kullanıcı, firma, başvuru ve evrakları ekler.
// Bölümün staj komisyonu üyeleri web sayfasında yayımlanmadığı için komisyon hesapları görev adıyla açılır
// ("Staj Komisyonu Başkanı / Üyesi"); gerçek adlar komisyon panelinden (Admin > Komisyon Üyeleri) girilebilir.
// Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. Tüm demo hesapların şifresi: Staj123!
//
// Takvim bölümün staj sürecine göre: bilgilendirme toplantısı Mart'ın ilk haftası, Form-2 Mayıs sonuna kadar,
// sonuçlar Mart/Nisan/Mayıs/Haziran'ın ilk haftası, staj defteri güz döneminin ikinci haftası sonuna kadar.
public static class DemoVeriYukleyici
{
    public const string DemoSifre = "Staj123!";

    public const string BolumBaskaniEmail = "mekatronik.bolumbaskani@selcuk.edu.tr";
    public const string KptoEmail = "kpto@selcuk.edu.tr";
    public const string KomisyonBaskaniEmail = "komisyon.baskani@mekatronik.example";
    public const string KomisyonUye1Email = "komisyon.uye1@mekatronik.example";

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
            BasvuruSonTarihi = new(2026, 5, 29), EvrakSonTarihi = new(2026, 6, 10), RaporSonTarihi = new(2026, 10, 2), AktifMi = false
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
            BasvuruSonTarihi = new(2027, 5, 31), EvrakSonTarihi = new(2027, 6, 10), RaporSonTarihi = new(2027, 10, 1), AktifMi = true
        };
        db.AkademikDonemler.AddRange(yaz2026, guz2026, yaz2027);

        // --- KPTO (fakülte birimi) ve bölüm başkanlığı birim hesapları ---
        var kpto = K(KptoEmail, Rol.Kpto, "KPTO", "", "0332 223 00 10");
        db.Kullanicilar.Add(kpto);
        db.Kullanicilar.Add(K(BolumBaskaniEmail, Rol.BolumBaskani, BolumBaskaniFormViewModel.BirimAdi, "", "0332 223 00 04"));

        // --- Bölüm Staj Komisyonu (görev adıyla; gerçek adlar panelden girilebilir) ---
        var baskan = new KomisyonUyesi { Kullanici = K(KomisyonBaskaniEmail, Rol.Komisyon, "Staj Komisyonu", "Başkanı"), Unvan = "", Gorev = KomisyonGorevi.Baskan };
        var uye1 = new KomisyonUyesi { Kullanici = K(KomisyonUye1Email, Rol.Komisyon, "Staj Komisyonu", "Üyesi"), Unvan = "", Gorev = KomisyonGorevi.Uye };
        db.KomisyonUyeleri.AddRange(baskan, uye1);

        // --- Firmalar (kurgusal) ---
        var konyaRobotik = new Firma
        {
            FirmaAdi = "Konya Robotik ve Otomasyon Sistemleri A.Ş.", FaaliyetAlani = FaaliyetAlani.OtomasyonRobotik, Sektor = "Endüstriyel Robot Hücreleri ve Özel Otomasyon",
            Adres = "Konya Teknokent, Selçuklu", Sehir = "Konya", Telefon = "0332 111 51 51", Eposta = "ik@konyarobotik.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Robot hücresi tasarımı, PLC programlama ve devreye alma birimleri var; sorumlular mekatronik mühendisi."
        };
        var anadoluSavunma = new Firma
        {
            FirmaAdi = "Anadolu Savunma Sistemleri A.Ş.", FaaliyetAlani = FaaliyetAlani.SavunmaHavacilik, Sektor = "Elektromekanik Savunma Sistemleri",
            Adres = "Ankara Uzay ve Havacılık İhtisas OSB, Kahramankazan", Sehir = "Ankara", Telefon = "0312 222 62 62", Eposta = "staj@anadolusavunma.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Hareket kontrol, gömülü yazılım ve test birimleri var."
        };
        var egeOzelMakine = new Firma
        {
            FirmaAdi = "Ege Özel Makine ve Otomasyon Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.MakineImalati, Sektor = "Paketleme ve Dolum Makineleri",
            Adres = "Kemalpaşa Organize Sanayi Bölgesi", Sehir = "İzmir", Telefon = "0232 333 73 73", Eposta = "info@egeozelmakine.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var bursaOtomotiv = new Firma
        {
            FirmaAdi = "Bursa Otomotiv Mekatronik Sistemleri A.Ş.", FaaliyetAlani = FaaliyetAlani.Otomotiv, Sektor = "Elektronik Fren ve Direksiyon Sistemleri",
            Adres = "Nilüfer Organize Sanayi Bölgesi", Sehir = "Bursa", Telefon = "0224 444 84 84", Eposta = "kariyer@bursaotomotiv.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var karatayGomulu = new Firma
        {
            FirmaAdi = "Karatay Gömülü Elektronik Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.GomuluSistemler, Sektor = "Kontrol Kartı Tasarımı",
            Adres = "Fevzi Çakmak Mah., Karatay", Sehir = "Konya", Telefon = "0332 555 95 95", Eposta = "iletisim@karataygomulu.example",
            OnayDurumu = FirmaOnayDurumu.Beklemede // komisyonun firma uygunluk kararını sunumda göstermek için
        };
        var suTeknik = new Firma
        {
            FirmaAdi = "Selçuk Üniversitesi Yapı İşleri ve Teknik Daire Başkanlığı", FaaliyetAlani = FaaliyetAlani.BakimOtomasyonBirimi, Sektor = "Kampüs Bina Otomasyonu ve Bakım",
            Adres = "Alaeddin Keykubat Yerleşkesi, Selçuklu", Sehir = "Konya", UniversiteKurumuMu = true,
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Üniversite kurumu: stajlardan yalnızca biri burada yapılabilir (Yönerge 7-b)."
        };
        db.Firmalar.AddRange(konyaRobotik, anadoluSavunma, egeOzelMakine, bursaOtomotiv, karatayGomulu, suTeknik);

        // --- İşyeri sorumluları (kurgusal) ---
        var muh1 = new IsyeriSorumlusu { Kullanici = K("muhendis@konyarobotik.example", Rol.IsyeriSorumlusu, "Emre", "Tunç", "0532 000 30 01"), Firma = konyaRobotik, Unvan = "Robotik Otomasyon Şefi", MezuniyetBolumu = MezuniyetBolumu.MekatronikMuhendisligi, MezunUniversite = "Selçuk Üniversitesi", MezuniyetYili = 2013 };
        var muh2 = new IsyeriSorumlusu { Kullanici = K("muhendis@anadolusavunma.example", Rol.IsyeriSorumlusu, "Gizem", "Karaca", "0532 000 30 02"), Firma = anadoluSavunma, Unvan = "Kıdemli Sistem Mühendisi", MezuniyetBolumu = MezuniyetBolumu.KontrolOtomasyonMuhendisligi, MezunUniversite = "Gazi Üniversitesi", MezuniyetYili = 2015 };
        var muh3 = new IsyeriSorumlusu { Kullanici = K("muhendis@egeozelmakine.example", Rol.IsyeriSorumlusu, "Murat", "Ekinci", "0532 000 30 03"), Firma = egeOzelMakine, Unvan = "Tasarım Mühendisi", MezuniyetBolumu = MezuniyetBolumu.MakineMuhendisligi, MezunUniversite = "Ege Üniversitesi", MezuniyetYili = 2017 };
        db.IsyeriSorumlulari.AddRange(muh1, muh2, muh3);

        // --- Öğrenciler (kurgusal) ---
        // Bölüm numaraları 233304 veya 233314 ile başlar. T.C. Kimlik No'lar gerçek değildir.
        Ogrenci O(string ad, string soyad, string no, string tcknIlk9, byte sinif, byte yariyil) =>
            new() { Kullanici = K(Dogrulama.OgrenciEpostasi(no), Rol.Ogrenci, ad, soyad, "0555 000 00 00"), OgrenciNo = no, TCKN = Dogrulama.TcknTamamla(tcknIlk9), Sinif = sinif, TamamlananYariyil = yariyil };

        var deniz = O("Deniz", "Yalçın", "233304047", "100000074", 4, 6);
        var kerem = O("Kerem", "Aslan", "233314015", "100000082", 4, 6);
        var sude = O("Sude", "Erdem", "233304033", "100000090", 3, 6);
        db.Ogrenciler.AddRange(deniz, kerem, sude);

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
            var icerik = DemoPdf.Olustur(tip.Ad, "Selcuk Universitesi Mekatronik Muhendisligi", $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})",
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

        // 1) Deniz Yalçın (233304047): 2025-2026 yazında Staj 1'i Konya Robotik'te tamamladı, BAŞARILI.
        var dStaj1 = Basvuru(deniz, konyaRobotik, muh1, yaz2026, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Robotik Otomasyon", new(2026, 6, 22), BasvuruDurumu.Basarili);
        dStaj1.OlusturmaTarihi = new DateTime(2026, 4, 20, 10, 0, 0);
        dStaj1.GonderimTarihi = new DateTime(2026, 5, 18, 10, 0, 0);
        dStaj1.KabulEdilenGunSayisi = 20;
        dStaj1.SonucIlanTarihi = new DateTime(2026, 10, 16, 15, 0, 0);
        dStaj1.MulakatTarihi = new DateTime(2026, 10, 8, 14, 0, 0);
        dStaj1.MulakatYeri = "Mekatronik Mühendisliği Toplantı Salonu";
        await DefterDoldurAsync(dosyalar, dStaj1, tatiller, bugun, onayli: true);
        dStaj1.IsyeriDegerlendirmesi = new IsyeriDegerlendirmesi
        {
            Sorumlu = muh1, IseIlgiVeIstek = 5, MeslekiBilgi = 4, CalismaHizi = 5, Sorumluluk = 5, IletisimVeUyum = 4, DevamDuzeni = 5, KurumKurallarinaUyum = 5,
            DevamYeterliMi = true, GenelSonuc = IsyeriSonucu.Basarili,
            Gorus = "Robot hücresinin PLC ve HMI tarafında hızla sorumluluk aldı; devreye alma testlerinde titiz çalıştı.",
            DegerlendirmeTarihi = new DateTime(2026, 7, 20, 16, 0, 0)
        };
        dStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye1, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve Form-2 uygun.", KararTarihi = new DateTime(2026, 6, 1, 11, 0, 0) });
        dStaj1.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = KararSonucu.Basarili, KabulEdilenGun = 20, MulakatTarihi = dStaj1.MulakatTarihi, Gerekce = "Staj defteri ve mülakat başarılı.", KararTarihi = dStaj1.SonucIlanTarihi.Value });
        foreach (var kod in new[] { EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Sgk, EvrakKodlari.Rapor })
            await Evrak(dStaj1, kod, deniz.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod is EvrakKodlari.Form2 or EvrakKodlari.Rapor);
        dStaj1.UcretAliyorMu = false;
        dStaj1.UcretBeyanTarihi = new DateTime(2026, 6, 23, 9, 0, 0);

        // 2) Kerem Aslan (233314015): devam zorunlu dersi kalmadığını beyan eden 4. sınıf öğrencisi; Staj 1 ve Staj 2'yi
        //    ders döneminde ARKA ARKAYA, aynı işletmenin FARKLI birimlerinde yapıyor (Yönerge 5-a). Staj 1 sürüyor;
        //    Staj 2 komisyonca onaylandı, SGK girişi KPTO'da bekliyor. Bir günlük mazeret izni komisyon onayında.
        var kBaslangic = bugun.AddDays(-12);
        while (kBaslangic.DayOfWeek != DayOfWeek.Monday) kBaslangic = kBaslangic.AddDays(-1);
        var kStaj1 = Basvuru(kerem, anadoluSavunma, muh2, guz2026, StajAsamasi.Staj1, StajDonemiTipi.DersDonemi, "Hareket Kontrol Sistemleri", kBaslangic, BasvuruDurumu.DevamEdiyor);
        kStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye1, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve evraklar uygun; ders programı stajla çakışmıyor.", KararTarihi = kBaslangic.AddDays(-30).ToDateTime(new TimeOnly(14, 0)) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript, EvrakKodlari.Sgk })
            await Evrak(kStaj1, kod, kerem.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        kStaj1.UcretAliyorMu = true;
        kStaj1.UcretBeyanTarihi = kBaslangic.AddDays(1).ToDateTime(new TimeOnly(9, 0));
        await Evrak(kStaj1, EvrakKodlari.Dekont, kerem.Kullanici, EvrakDurumu.Bekliyor);
        await DefterDoldurAsync(dosyalar, kStaj1, tatiller, bugun, onayli: false);

        var izinGunu = bugun.AddDays(2);
        while (!IsGunuHesaplayici.IsGunuMu(izinGunu, false, tatiller)) izinGunu = izinGunu.AddDays(1);
        if (izinGunu <= kStaj1.BitisTarihi)
            kStaj1.Izinler.Add(new StajIzni
            {
                Tur = IzinTuru.Mazeret, BaslangicTarihi = izinGunu, GunSayisi = 1, Durum = IzinDurumu.Bekliyor,
                Aciklama = "Bölümdeki bitirme projesi ara sunumuna katılmam gerekiyor; işyeri sorumlum bilgilendirildi.",
                EskiBitisTarihi = kStaj1.BitisTarihi, YeniBitisTarihi = IzinKurallari.YeniBitisTarihi(kStaj1, 1, tatiller),
                KaydedenKullanici = kerem.Kullanici, KayitTarihi = DateTime.Now.AddHours(-2)
            });

        var kStaj2Baslangic = kStaj1.BitisTarihi.AddDays(1);
        while (!IsGunuHesaplayici.IsGunuMu(kStaj2Baslangic, false, tatiller)) kStaj2Baslangic = kStaj2Baslangic.AddDays(1);
        var kStaj2 = Basvuru(kerem, anadoluSavunma, muh2, guz2026, StajAsamasi.Staj2, StajDonemiTipi.DersDonemi, "Gömülü Yazılım ve Test", kStaj2Baslangic, BasvuruDurumu.KomisyonOnayladi);
        kStaj2.OlusturmaTarihi = kBaslangic.AddDays(-10).ToDateTime(new TimeOnly(10, 0));
        kStaj2.GonderimTarihi = kBaslangic.AddDays(-9).ToDateTime(new TimeOnly(10, 0));
        kStaj2.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj 1 ile arka arkaya; aynı işletmenin farklı birimi (Gömülü Yazılım ve Test).", KararTarihi = DateTime.Now.AddDays(-3) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript })
            await Evrak(kStaj2, kod, kerem.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        kStaj2.Duzenlemeler.Add(new BasvuruDuzenlemesi
        {
            Kullanici = kerem.Kullanici, Durum = BasvuruDurumu.KomisyonOnayladi, Tarih = DateTime.Now.AddDays(-1),
            Degisiklikler = "Departman: Test → Gömülü Yazılım ve Test"
        });

        // 3) Sude Erdem (233304033): 2026-2027 yazı için Staj 1 başvurusunu gönderdi; komisyonun incelemesini bekliyor
        var sStaj1 = Basvuru(sude, egeOzelMakine, muh3, yaz2027, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Makine Tasarım ve Otomasyon", new(2027, 6, 21), BasvuruDurumu.Gonderildi);
        sStaj1.OlusturmaTarihi = DateTime.Now.AddDays(-4);
        sStaj1.GonderimTarihi = DateTime.Now.AddDays(-3);
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas })
            await Evrak(sStaj1, kod, sude.Kullanici, EvrakDurumu.Bekliyor);

        // SGK: Deniz'in girişi ve çıkışı yapıldı; Kerem'in Staj 1 girişi yapıldı, Staj 2 girişi bekliyor
        foreach (var b in new[] { dStaj1, kStaj1 })
        {
            b.SgkGirisTarihi = b.BaslangicTarihi;
            b.SgkGirisKayitTarihi = b.BaslangicTarihi.AddDays(-5).ToDateTime(new TimeOnly(11, 0));
            b.SgkGirisYapan = kpto;
        }
        dStaj1.SgkCikisTarihi = dStaj1.BitisTarihi;
        dStaj1.SgkCikisKayitTarihi = dStaj1.BitisTarihi.AddDays(2).ToDateTime(new TimeOnly(11, 0));
        dStaj1.SgkCikisYapan = kpto;

        db.StajBasvurulari.AddRange(dStaj1, kStaj1, kStaj2, sStaj1);

        // --- Firma havuzu: işyeri sorumlularının yayınladığı staj ilanları ---
        var robotIlani = new StajIlani
        {
            Firma = konyaRobotik, Sorumlu = muh1, Baslik = "Robot Programlama ve Devreye Alma Stajyeri", Departman = "Robotik Otomasyon",
            FaaliyetAlani = FaaliyetAlani.OtomasyonRobotik, StajTuru = StajTuru.Zorunlu, Kontenjan = 3, BaslangicTarihi = new(2027, 6, 21), SonBasvuruTarihi = new(2027, 5, 15),
            IletisimEposta = "ik@konyarobotik.example", OlusturmaTarihi = DateTime.Now.AddDays(-6),
            Aciklama = "Endüstriyel robot programlama, güvenlik tarayıcıları, PLC-robot haberleşmesi ve hücre devreye alma çalışmaları. Kontrol sistemleri dersini almış olmak beklenir."
        };
        db.StajIlanlari.AddRange(
            robotIlani,
            new StajIlani
            {
                Firma = egeOzelMakine, Sorumlu = muh3, Baslik = "Makine Tasarım ve Otomasyon Stajyeri", Departman = "Tasarım ve Ar-Ge",
                FaaliyetAlani = FaaliyetAlani.MakineImalati, StajTuru = StajTuru.Zorunlu, Kontenjan = 2, SonBasvuruTarihi = new(2027, 4, 30),
                IletisimEposta = "info@egeozelmakine.example", OlusturmaTarihi = DateTime.Now.AddDays(-3),
                Aciklama = "Paketleme makineleri için mekanik tasarım, servo eksen seçimi ve PLC programlamaya katılım. CAD programı bilgisi beklenir."
            });

        // Deniz, Staj 2 için Konya Robotik'in robot programlama ilanına başvurdu; Emre Tunç'un kararını bekliyor
        db.IlanBasvurulari.Add(new IlanBasvurusu
        {
            Ilan = robotIlani, Ogrenci = deniz, BasvuruTarihi = DateTime.Now.AddHours(-20),
            Not = "Staj 1'imi sizin PLC/HMI biriminizde yaptım; Staj 2'mi farklı bir birimde, robot programlama tarafında yapmak istiyorum."
        });

        // --- Bildirimler (sunumda zil ikonunda görünsün) ---
        db.Bildirimler.AddRange(
            new Bildirim { Kullanici = muh1.Kullanici, Baslik = "Staj ilanınıza yeni başvuru", Mesaj = "Deniz Yalçın (4. sınıf) \"Robot Programlama ve Devreye Alma Stajyeri\" ilanınıza başvurdu. Başvuruyu inceleyip kabul ya da ret veriniz.", Link = "/Sorumlu/Ilanlar", Tarih = DateTime.Now.AddHours(-20) },
            new Bildirim { Kullanici = muh2.Kullanici, Baslik = "Defter günleri onayınızı bekliyor", Mesaj = "Kerem Aslan – Staj 1 defterinde onay bekleyen günler var.", Link = "/Sorumlu/Defter", Tarih = DateTime.Now.AddHours(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "KPTO'ya yeni başvuru: SGK işe giriş yapılacak", Mesaj = $"Kerem Aslan (233314015) – Staj 2 başlangıcı {kStaj2Baslangic:dd.MM.yyyy}, Anadolu Savunma Sistemleri A.Ş.", Link = "/Kpto/Panel", Tarih = DateTime.Now.AddDays(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "Yeni staj ücreti dekontu", Mesaj = "Kerem Aslan – Staj 1 için dekont yükledi.", Link = "/Kpto/Panel/Dekontlar", Tarih = DateTime.Now.AddHours(-5) },
            new Bildirim { Kullanici = kerem.Kullanici, Baslik = "Staj başvurunuz onaylandı", Mesaj = "Staj 2 – Anadolu Savunma Sistemleri A.Ş. başvurunuz komisyon tarafından onaylandı. Başvurunuz sigorta (SGK) girişi için KPTO'ya gönderildi.", Link = "/Ogrenci/Basvuru", Tarih = DateTime.Now.AddDays(-3) });
        foreach (var uye in new[] { baskan, uye1 })
        {
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni izin talebi", Mesaj = "Kerem Aslan (233314015) – Staj 1, Anadolu Savunma Sistemleri A.Ş.: Mazeret İzni, 1 iş günü.", Link = "/Komisyon/Izinler", Tarih = DateTime.Now.AddHours(-2) });
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni staj başvurusu", Mesaj = "Sude Erdem (233304033) – Staj 1, Ege Özel Makine ve Otomasyon Ltd. Şti. başvurusunu gönderdi.", Link = "/Komisyon/Basvurular", Tarih = DateTime.Now.AddDays(-3) });
        }

        // --- Duyurular (bölümün staj süreci) ---
        var duyuran = baskan.Kullanici;
        db.Duyurular.AddRange(
            new Duyuru { Baslik = "Staj Bilgilendirme Toplantısı", Icerik = "Staj 1 ve Staj 2 yapacak öğrencilerimiz için staj bilgilendirme toplantısı Mart ayının ilk haftası yapılır. Toplantıdan önce Fakülte Staj Uygulama Yönergesi'ni okuyunuz.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-8) },
            new Duyuru { Baslik = "2026-2027 Yaz Stajı Başvuruları", Icerik = "Staj Kabul Formu (Form-2) eksiksiz, hatasız ve fotoğraflı olarak doldurulup SPAS belgesiyle birlikte en geç Mayıs ayı sonuna kadar sisteme yüklenmelidir. Başvuru sonuçları Mart, Nisan, Mayıs ve Haziran aylarının ilk haftasında açıklanır.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-5) },
            new Duyuru { Baslik = "Zorunlu Staj Belgesi ve Onaylı Form-2", Icerik = "Firma sizden Zorunlu Staj Belgesi ya da Form-2'nin onaylı nüshasını isterse staj komisyonu üyeleri ile iletişime geçerek temin edebilirsiniz.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-4) },
            new Duyuru { Baslik = "Staj Defteri Artık Sistem Üzerinden", Icerik = "Staj defteri stajın ilk gününden itibaren her gün dijital olarak sisteme yazılır ve o günün rapor sayfası yüklenir; işyeri sorumlusu günleri sistemden onaylar. Devam takibi (Form-3) de defter onaylarıyla yapılır.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-2) },
            new Duyuru { Baslik = "Stajı Bırakma ve Rapor Durumu", Icerik = "Stajı bırakan veya rapor alan öğrenci aynı gün durumunu staj komisyonuna bildirmekle yükümlüdür; izin talebinizi sistem üzerinden yapınız.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-1) },
            new Duyuru { Baslik = "2025-2026 Yaz Stajı Sonuçları Açıklandı", Icerik = "Değerlendirmesi tamamlanan stajların sonuçları öğrenci panelinde görüntülenebilir. Sonuçlara ilandan itibaren 1 hafta içinde itiraz edilebilir.", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 10, 16, 15, 0, 0) });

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
        ("İşyeri tanıtımı ve iş güvenliği eğitimi", "Firmanın organizasyon yapısı, üretim ve Ar-Ge birimleri tanıtıldı. Robot hücrelerinde çalışma güvenliği, kilitleme-etiketleme ve acil durdurma devreleri anlatıldı; İSG eğitim formunu imzaladım."),
        ("Mekatronik sistemin incelenmesi", "Bir paketleme makinesinin mekanik, elektrik-elektronik ve yazılım bileşenleri incelendi. Sensör, aktüatör ve kontrolcü arasındaki sinyal akışı blok diyagram olarak çizildi."),
        ("Elektrik ve pnömatik şemaların okunması", "Makinenin kuvvet, kumanda ve pnömatik devre şemaları incelendi. Valf adası, silindirler ve sınır anahtarlarının şemadaki karşılıkları sahada bulundu."),
        ("PLC donanımı ve I/O listesi", "PLC'nin CPU, dijital/analog giriş-çıkış ve haberleşme modülleri incelendi. Makinenin giriş-çıkış listesi hazırlanarak sensör ve aktüatörlerin bağlı olduğu kanallar belgelendi."),
        ("PLC programlama", "Bir konveyör ve ayırma istasyonu için merdiven diyagramı ile sıralı kontrol programı yazıldı; zamanlayıcı ve sayıcılar kullanıldı. Program simülasyonda test edildi."),
        ("Servo motor ve sürücü ayarları", "Bir eksen için servo sürücünün motor parametreleri, hız ve konum döngüsü kazançları ayarlandı. Referans noktası alma (homing) ve konumlama testleri yapıldı."),
        ("Endüstriyel robot programlama", "Robotun koordinat sistemleri, takım ve iş parçası tanımları öğrenildi. Öğretme paneliyle basit bir al-bırak programı yazılıp düşük hızda denendi."),
        ("Robot-PLC haberleşmesi", "Robot kontrolcüsü ile PLC arasındaki dijital sinyal alışverişi ve endüstriyel ağ bağlantısı incelendi. Döngü başlatma, hata ve hazır sinyallerinin zamanlaması kontrol edildi."),
        ("HMI ekran tasarımı", "Operatör panelinde makine durumunu, alarm listesini ve reçete seçimini gösteren ekranlar tasarlandı. PLC değişkenleri ile ekran nesneleri eşleştirildi."),
        ("Sensörler ve görüntü işleme", "Endüktif, optik ve lazer mesafe sensörlerinin ayarları yapıldı. Kalite kontrol istasyonundaki kameranın parça tanıma ayarları incelendi."),
        ("Gömülü sistem uygulaması", "Mikrodenetleyici tabanlı bir kontrol kartında sensör okuma ve PWM ile motor sürme kodu incelendi. Seri haberleşme ile PLC'ye veri gönderme denendi."),
        ("Mekanik tasarım ve CAD", "Bir tutucu (gripper) parçasının 3B modeli CAD programında çizildi. Montaj içinde çakışma kontrolü yapılıp teknik resmi hazırlandı."),
        ("Pnömatik ve hidrolik sistemler", "Makinedeki pnömatik silindirlerin hız ve kuvvet ayarları, hidrolik ünitenin basınç kontrolü incelendi. Hava tüketimi hesabı yapıldı."),
        ("Kontrol döngüsü ayarı", "Bir sıcaklık kontrol döngüsünde PID parametreleri adım cevabına göre ayarlandı. Aşma ve yerleşme süreleri ölçülerek raporlandı."),
        ("Bakım ve arıza analizi", "Makinenin periyodik bakım planı incelendi. Sık görülen bir sensör arızasının kök nedeni araştırılıp önleyici çözüm önerildi."),
        ("Endüstriyel haberleşme ağları", "Tesisteki fieldbus ve Ethernet tabanlı ağ yapısı, cihaz adresleri ve ağ topolojisi incelendi. Bir haberleşme hatasının teşhisine katılındı."),
        ("Makine güvenliği", "Güvenlik rölesi, ışık perdesi ve kapı kilitleri ile oluşturulan güvenlik devresi incelendi. Güvenlik fonksiyonlarının test adımları uygulandı."),
        ("Devreye alma ve kabul testleri", "Yeni bir makinenin devreye alma kontrol listesi uygulandı; I/O testleri, eksen hareketleri ve çevrim süresi ölçümleri yapıldı."),
        ("Teknik dokümantasyon", "Devreye alınan makine için kullanım ve bakım talimatı, I/O listesi ve program açıklamaları hazırlandı."),
        ("Staj değerlendirmesi ve sunum", "Staj süresince yapılan çalışmalar sorumlu mühendise sunuldu ve staj değerlendirme görüşmesi tamamlandı."),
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

            KayitliDosya? sayfa = null;
            if (!gelmedi)
                sayfa = await dosyalar.KaydetAsync(DemoPdf.Olustur(
                    "STAJ RAPORU - Sayfa " + gunNo,
                    "T.C. Selcuk Universitesi Teknoloji Fakultesi Mekatronik Muhendisligi Bolumu",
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
