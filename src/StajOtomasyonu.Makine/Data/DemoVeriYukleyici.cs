using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// MAKİNE MÜHENDİSLİĞİ: veritabanı boşsa sunum için örnek kullanıcı, firma, başvuru ve evrakları ekler.
// Komisyon üyeleri bölümün gerçek staj komisyonudur (adları bölüm web sayfasından); e-posta adresleri gerçek değildir.
// Öğrenciler, firmalar ve işyeri sorumluları kurgusaldır. Tüm demo hesapların şifresi: Staj123!
//
// Takvim Bölüm Staj Yönergesi'ne göre: başvurular Mart'ın ilk haftası başlar, Nisan'ın son iş günü biter; sonuçlar Mayıs'ın
// ilk haftası ilan edilir; Form-5 Taahhütname Mayıs'ın 2. haftası; staj raporu Eylül'ün son haftası teslim edilir.
// Staj 1 = Üretim Stajı, Staj 2 = Organizasyon Stajı.
public static class DemoVeriYukleyici
{
    public const string DemoSifre = "Staj123!";

    public const string BolumBaskaniEmail = "makine.bolumbaskani@selcuk.edu.tr";
    public const string KptoEmail = "kpto@selcuk.edu.tr";
    public const string KomisyonBaskaniEmail = "komisyon.baskani@makine.example";
    public const string KomisyonUye1Email = "komisyon.uye1@makine.example";
    public const string KomisyonUye2Email = "komisyon.uye2@makine.example";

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

        // --- Dönemler (Bölüm Staj Yönergesi takvimi) ---
        var yaz2026 = new AkademikDonem
        {
            AkademikYil = "2025-2026", DonemTipi = DonemTipi.Yaz,
            BaslangicTarihi = new(2026, 6, 22), BitisTarihi = new(2026, 9, 18),
            BasvuruSonTarihi = new(2026, 4, 30), EvrakSonTarihi = new(2026, 5, 15), RaporSonTarihi = new(2026, 9, 30), AktifMi = false
        };
        // Ders döneminde staj: devam zorunlu dersi kalmamış 4. sınıf öğrencileri, komisyon onayıyla (Yönerge 5-e)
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
            BasvuruSonTarihi = new(2027, 4, 30), EvrakSonTarihi = new(2027, 5, 14), RaporSonTarihi = new(2027, 9, 30), AktifMi = true
        };
        db.AkademikDonemler.AddRange(yaz2026, guz2026, yaz2027);

        // --- KPTO (fakülte birimi) ve bölüm başkanlığı birim hesapları ---
        var kpto = K(KptoEmail, Rol.Kpto, "KPTO", "", "0332 223 00 10");
        db.Kullanicilar.Add(kpto);
        db.Kullanicilar.Add(K(BolumBaskaniEmail, Rol.BolumBaskani, BolumBaskaniFormViewModel.BirimAdi, "", "0332 223 00 03"));

        // --- Makine Mühendisliği Bölüm Staj Komisyonu (bölüm web sayfası) ---
        var baskan = new KomisyonUyesi { Kullanici = K(KomisyonBaskaniEmail, Rol.Komisyon, "Mustafa", "KUNTOĞLU"), Unvan = "Doç. Dr.", Gorev = KomisyonGorevi.Baskan };
        var uye1 = new KomisyonUyesi { Kullanici = K(KomisyonUye1Email, Rol.Komisyon, "Havva", "DEMİRPOLAT"), Unvan = "Dr. Öğr. Üyesi", Gorev = KomisyonGorevi.Uye };
        var uye2 = new KomisyonUyesi { Kullanici = K(KomisyonUye2Email, Rol.Komisyon, "Ayşe Sena", "YAMANER"), Unvan = "Arş. Gör.", Gorev = KomisyonGorevi.Uye };
        db.KomisyonUyeleri.AddRange(baskan, uye1, uye2);

        // --- Firmalar (kurgusal) ---
        var selcukluDokum = new Firma
        {
            FirmaAdi = "Selçuklu Döküm ve Makine Sanayi A.Ş.", FaaliyetAlani = FaaliyetAlani.DokumIsilIslem, Sektor = "Döküm, Isıl İşlem ve Tarım Makineleri",
            Adres = "Konya Organize Sanayi Bölgesi, Selçuklu", Sehir = "Konya", Telefon = "0332 111 31 31", Eposta = "ik@selcukludokum.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Döküm, ısıl işlem, talaşlı imalat ve montaj yapılıyor; 85 çalışan, 4 makine mühendisi. Üretim ve organizasyon stajına uygun."
        };
        var anadoluOtomotiv = new Firma
        {
            FirmaAdi = "Anadolu Otomotiv Yan Sanayi A.Ş.", FaaliyetAlani = FaaliyetAlani.Otomotiv, Sektor = "Otomotiv Şasi ve Fren Parçaları",
            Adres = "Nilüfer Organize Sanayi Bölgesi", Sehir = "Bursa", Telefon = "0224 222 42 42", Eposta = "staj@anadoluotomotiv.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "450 personel; üretim planlama, kalite, tasarım, bakım ve satın alma birimleri var. Organizasyon stajına uygun."
        };
        var karatayKalip = new Firma
        {
            FirmaAdi = "Karatay Kalıp ve Pres Sanayi Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.KalipSekillendirme, Sektor = "Sac Metal Kalıp ve Pres Parçaları",
            Adres = "Büsan Organize Sanayi Bölgesi, Karatay", Sehir = "Konya", Telefon = "0332 333 53 53", Eposta = "info@karataykalip.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Kalıp imalatı (talaşlı), pres, kaynak ve montaj yapılıyor; 32 çalışan."
        };
        var egeEnerji = new Firma
        {
            FirmaAdi = "Ege Enerji ve İklimlendirme Sistemleri A.Ş.", FaaliyetAlani = FaaliyetAlani.EnerjiTesisat, Sektor = "Isı Pompası ve Klima Santrali Üretimi",
            Adres = "Atatürk Organize Sanayi Bölgesi, Çiğli", Sehir = "İzmir", Telefon = "0232 444 64 64", Eposta = "kariyer@egeenerji.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        // Bölüm yönergesine göre "sadece talaşlı işlem yapan" kuruluşta üretim stajı yapılamaz: komisyon kararını sunumda göstermek için
        var hassasTalasli = new Firma
        {
            FirmaAdi = "Konya Hassas Talaşlı İmalat Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.TalasliImalat, Sektor = "CNC Fason Talaşlı İşleme",
            Adres = "Fevzi Çakmak Mah., Karatay", Sehir = "Konya", Telefon = "0332 555 75 75", Eposta = "iletisim@hassastalasli.example",
            OnayDurumu = FirmaOnayDurumu.Beklemede
        };
        var suTeknik = new Firma
        {
            FirmaAdi = "Selçuk Üniversitesi Yapı İşleri ve Teknik Daire Başkanlığı", FaaliyetAlani = FaaliyetAlani.DigerSanayi, Sektor = "Kampüs Isıtma Merkezi ve Mekanik Tesisat",
            Adres = "Alaeddin Keykubat Yerleşkesi, Selçuklu", Sehir = "Konya", UniversiteKurumuMu = true,
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Üniversite kurumu: stajlardan yalnızca biri burada yapılabilir (Yönerge 7-b)."
        };
        db.Firmalar.AddRange(selcukluDokum, anadoluOtomotiv, karatayKalip, egeEnerji, hassasTalasli, suTeknik);

        // --- İşyeri sorumluları (kurgusal): mühendis veya teknik öğretmen ---
        var muh1 = new IsyeriSorumlusu { Kullanici = K("muhendis@selcukludokum.example", Rol.IsyeriSorumlusu, "Hakan", "Güler", "0532 000 20 01"), Firma = selcukluDokum, Unvan = "Üretim Müdürü", MezuniyetBolumu = MezuniyetBolumu.MakineMuhendisligi, MezunUniversite = "Selçuk Üniversitesi", MezuniyetYili = 2010 };
        var muh2 = new IsyeriSorumlusu { Kullanici = K("muhendis@anadoluotomotiv.example", Rol.IsyeriSorumlusu, "Derya", "Aksu", "0532 000 20 02"), Firma = anadoluOtomotiv, Unvan = "Üretim Planlama Mühendisi", MezuniyetBolumu = MezuniyetBolumu.ImalatMuhendisligi, MezunUniversite = "Bursa Uludağ Üniversitesi", MezuniyetYili = 2015 };
        var muh3 = new IsyeriSorumlusu { Kullanici = K("muhendis@karataykalip.example", Rol.IsyeriSorumlusu, "Serkan", "Uçar", "0532 000 20 03"), Firma = karatayKalip, Unvan = "Kalıphane Şefi (Teknik Öğretmen)", MezuniyetBolumu = MezuniyetBolumu.MakineOgretmenligi, MezunUniversite = "Selçuk Üniversitesi", MezuniyetYili = 2008 };
        var muh4 = new IsyeriSorumlusu { Kullanici = K("muhendis@egeenerji.example", Rol.IsyeriSorumlusu, "Okan", "Yıldırım", "0532 000 20 04"), Firma = egeEnerji, Unvan = "Mekanik Tasarım Mühendisi", MezuniyetBolumu = MezuniyetBolumu.MakineMuhendisligi, MezunUniversite = "Dokuz Eylül Üniversitesi", MezuniyetYili = 2016 };
        db.IsyeriSorumlulari.AddRange(muh1, muh2, muh3, muh4);

        // --- Öğrenciler (kurgusal) ---
        // E-posta adresi öğrenci numarasından üretilir (numara@ogr.selcuk.edu.tr). T.C. Kimlik No'lar gerçek değildir.
        Ogrenci O(string ad, string soyad, string no, string tcknIlk9, byte sinif, byte yariyil) =>
            new() { Kullanici = K(Dogrulama.OgrenciEpostasi(no), Rol.Ogrenci, ad, soyad, "0555 000 00 00"), OgrenciNo = no, TCKN = Dogrulama.TcknTamamla(tcknIlk9), Sinif = sinif, TamamlananYariyil = yariyil };

        var burak = O("Burak", "Demir", "233303047", "100000041", 4, 6);
        var ayse = O("Ayşe", "Koç", "233303015", "100000058", 4, 6);
        var can = O("Can", "Öztürk", "233303033", "100000066", 3, 6);
        db.Ogrenciler.AddRange(burak, ayse, can);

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
            var icerik = DemoPdf.Olustur(tip.Ad, "Selcuk Universitesi Makine Muhendisligi", $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})",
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

        // 1) Burak Demir (233303047): 2025-2026 yazında Üretim Stajı'nı Selçuklu Döküm'de tamamladı, BAŞARILI.
        //    Organizasyon Stajı başvurusunu sunumda canlı olarak yapabilir (yönergeye göre mümkünse farklı bir kuruluşta).
        var bStaj1 = Basvuru(burak, selcukluDokum, muh1, yaz2026, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Döküm ve Talaşlı İmalat", new(2026, 6, 22), BasvuruDurumu.Basarili);
        bStaj1.OlusturmaTarihi = new DateTime(2026, 3, 16, 10, 0, 0);
        bStaj1.GonderimTarihi = new DateTime(2026, 4, 20, 10, 0, 0);
        bStaj1.KabulEdilenGunSayisi = 20;
        bStaj1.SonucIlanTarihi = new DateTime(2026, 10, 23, 15, 0, 0);
        bStaj1.MulakatTarihi = new DateTime(2026, 10, 14, 14, 0, 0);
        bStaj1.MulakatYeri = "Makine Mühendisliği Toplantı Salonu";
        await DefterDoldurAsync(dosyalar, bStaj1, tatiller, bugun, onayli: true);
        bStaj1.IsyeriDegerlendirmesi = new IsyeriDegerlendirmesi
        {
            Sorumlu = muh1, MeslekiBilgi = 4, IseIlgiVeIstek = 5, CalismaHizi = 4, IletisimVeUyum = 4, DevamDuzeni = 5, KurumKurallarinaUyum = 5, Sorumluluk = 5, KisilerArasiUyum = 5,
            DevamYeterliMi = true, GenelSonuc = IsyeriSonucu.Basarili,
            Gorus = "Döküm hattında kalıplama ve ergitme süreçlerini, talaşlı imalatta CNC tezgâh ayarlarını öğrendi; ölçme ve kalite kontrolde pratik kazandı.",
            GelisimOnerisi = "Teknik resimde geometrik toleranslandırma ve CAM programlama konularında kendini geliştirmesi faydalı olur.",
            DegerlendirmeTarihi = new DateTime(2026, 7, 20, 16, 0, 0)
        };
        bStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye1, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Üretim stajı için en az üç üretim tekniği uygulanıyor; SGK çalışan dökümü uygun.", KararTarihi = new DateTime(2026, 5, 6, 11, 0, 0) });
        bStaj1.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = KararSonucu.Basarili, KabulEdilenGun = 20, MulakatTarihi = bStaj1.MulakatTarihi, Gerekce = "İmalat ve montaj resimleri eksiksiz; mülakat başarılı.", KararTarihi = bStaj1.SonucIlanTarihi.Value });
        foreach (var kod in new[] { EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Sgk, EvrakKodlari.Rapor })
            await Evrak(bStaj1, kod, burak.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod is EvrakKodlari.Form2 or EvrakKodlari.Rapor);
        bStaj1.UcretAliyorMu = false;
        bStaj1.UcretBeyanTarihi = new DateTime(2026, 6, 23, 9, 0, 0);

        // 2) Ayşe Koç (233303015): devam zorunlu dersi kalmadığını beyan eden 4. sınıf öğrencisi; ders döneminde komisyon
        //    onayıyla Üretim Stajı'nı Karatay Kalıp'ta yapıyor (son günler sorumlu onayını bekliyor). Organizasyon Stajı,
        //    yönergeye uygun olarak farklı bir kuruluşta (Anadolu Otomotiv) arka arkaya; onaylandı, SGK girişi KPTO'da bekliyor.
        //    Bir günlük mazeret izni komisyon onayında.
        var aBaslangic = bugun.AddDays(-12);
        while (aBaslangic.DayOfWeek != DayOfWeek.Monday) aBaslangic = aBaslangic.AddDays(-1);
        var aStaj1 = Basvuru(ayse, karatayKalip, muh3, guz2026, StajAsamasi.Staj1, StajDonemiTipi.DersDonemi, "Kalıphane ve Pres", aBaslangic, BasvuruDurumu.DevamEdiyor);
        aStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye2, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Kalıp imalatı, pres, kaynak ve montaj yapılıyor; ders programı stajla çakışmıyor.", KararTarihi = aBaslangic.AddDays(-30).ToDateTime(new TimeOnly(14, 0)) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript, EvrakKodlari.Sgk })
            await Evrak(aStaj1, kod, ayse.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        aStaj1.UcretAliyorMu = true;
        aStaj1.UcretBeyanTarihi = aBaslangic.AddDays(1).ToDateTime(new TimeOnly(9, 0));
        await Evrak(aStaj1, EvrakKodlari.Dekont, ayse.Kullanici, EvrakDurumu.Bekliyor);
        await DefterDoldurAsync(dosyalar, aStaj1, tatiller, bugun, onayli: false);

        var izinGunu = bugun.AddDays(2);
        while (!IsGunuHesaplayici.IsGunuMu(izinGunu, false, tatiller)) izinGunu = izinGunu.AddDays(1);
        if (izinGunu <= aStaj1.BitisTarihi)
            aStaj1.Izinler.Add(new StajIzni
            {
                Tur = IzinTuru.Mazeret, BaslangicTarihi = izinGunu, GunSayisi = 1, Durum = IzinDurumu.Bekliyor,
                Aciklama = "Bölümdeki bitirme projesi ara sunumuna katılmam gerekiyor; işyeri sorumlum bilgilendirildi.",
                EskiBitisTarihi = aStaj1.BitisTarihi, YeniBitisTarihi = IzinKurallari.YeniBitisTarihi(aStaj1, 1, tatiller),
                KaydedenKullanici = ayse.Kullanici, KayitTarihi = DateTime.Now.AddHours(-2)
            });

        var aStaj2Baslangic = aStaj1.BitisTarihi.AddDays(1);
        while (!IsGunuHesaplayici.IsGunuMu(aStaj2Baslangic, false, tatiller)) aStaj2Baslangic = aStaj2Baslangic.AddDays(1);
        var aStaj2 = Basvuru(ayse, anadoluOtomotiv, muh2, guz2026, StajAsamasi.Staj2, StajDonemiTipi.DersDonemi, "Üretim Planlama", aStaj2Baslangic, BasvuruDurumu.KomisyonOnayladi);
        aStaj2.OlusturmaTarihi = aBaslangic.AddDays(-10).ToDateTime(new TimeOnly(10, 0));
        aStaj2.GonderimTarihi = aBaslangic.AddDays(-9).ToDateTime(new TimeOnly(10, 0));
        aStaj2.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Organizasyon stajı: 450 personel, en az 5 mühendislik fonksiyonu; Üretim Stajı ile arka arkaya, farklı kuruluşta.", KararTarihi = DateTime.Now.AddDays(-3) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript })
            await Evrak(aStaj2, kod, ayse.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        aStaj2.Duzenlemeler.Add(new BasvuruDuzenlemesi
        {
            Kullanici = ayse.Kullanici, Durum = BasvuruDurumu.KomisyonOnayladi, Tarih = DateTime.Now.AddDays(-1),
            Degisiklikler = "Departman: Kalite Planlama → Üretim Planlama"
        });

        // 3) Can Öztürk (233303033): 2026-2027 yazı için Üretim Stajı başvurusunu gönderdi; komisyonun incelemesini bekliyor
        var cStaj1 = Basvuru(can, egeEnerji, muh4, yaz2027, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Isı Pompası Üretim Hattı", new(2027, 6, 21), BasvuruDurumu.Gonderildi);
        cStaj1.OlusturmaTarihi = DateTime.Now.AddDays(-4);
        cStaj1.GonderimTarihi = DateTime.Now.AddDays(-3);
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas })
            await Evrak(cStaj1, kod, can.Kullanici, EvrakDurumu.Bekliyor);

        // SGK: Burak'ın girişi ve çıkışı yapıldı; Ayşe'nin Üretim Stajı girişi yapıldı, Organizasyon Stajı girişi bekliyor
        foreach (var b in new[] { bStaj1, aStaj1 })
        {
            b.SgkGirisTarihi = b.BaslangicTarihi;
            b.SgkGirisKayitTarihi = b.BaslangicTarihi.AddDays(-5).ToDateTime(new TimeOnly(11, 0));
            b.SgkGirisYapan = kpto;
        }
        bStaj1.SgkCikisTarihi = bStaj1.BitisTarihi;
        bStaj1.SgkCikisKayitTarihi = bStaj1.BitisTarihi.AddDays(2).ToDateTime(new TimeOnly(11, 0));
        bStaj1.SgkCikisYapan = kpto;

        db.StajBasvurulari.AddRange(bStaj1, aStaj1, aStaj2, cStaj1);

        // --- Firma havuzu: işyeri sorumlularının yayınladığı staj ilanları ---
        var planlamaIlani = new StajIlani
        {
            Firma = selcukluDokum, Sorumlu = muh1, Baslik = "Üretim Planlama ve Kalite Stajyeri (Organizasyon Stajı)", Departman = "Üretim Planlama",
            FaaliyetAlani = FaaliyetAlani.MakineImalati, StajTuru = StajTuru.Zorunlu, Kontenjan = 2, BaslangicTarihi = new(2027, 6, 21), SonBasvuruTarihi = new(2027, 4, 15),
            IletisimEposta = "ik@selcukludokum.example", OlusturmaTarihi = DateTime.Now.AddDays(-6),
            Aciklama = "Üretim planlama, stok kontrolü, kalite güvence ve bakım planlaması süreçlerinde çalışma. Organizasyon stajı için uygundur; teknik resim bilgisi beklenir."
        };
        db.StajIlanlari.AddRange(
            planlamaIlani,
            new StajIlani
            {
                Firma = karatayKalip, Sorumlu = muh3, Baslik = "Kalıphane ve CNC Stajyeri (Üretim Stajı)", Departman = "Kalıphane",
                FaaliyetAlani = FaaliyetAlani.KalipSekillendirme, StajTuru = StajTuru.Zorunlu, Kontenjan = 3, SonBasvuruTarihi = new(2027, 4, 30),
                IletisimEposta = "info@karataykalip.example", OlusturmaTarihi = DateTime.Now.AddDays(-3),
                Aciklama = "Sac metal kalıp imalatı, CNC freze ve tel erozyon tezgâhlarında çalışma, pres ayarları ve kalıp montajı. Üretim stajı için uygundur."
            });

        // Burak, Organizasyon Stajı için Selçuklu Döküm'ün planlama ilanına başvurdu; Hakan Güler'in kararını bekliyor
        db.IlanBasvurulari.Add(new IlanBasvurusu
        {
            Ilan = planlamaIlani, Ogrenci = burak, BasvuruTarihi = DateTime.Now.AddHours(-20),
            Not = "Üretim stajımı sizin döküm ve talaşlı imalat birimlerinizde yaptım; organizasyon stajımı üretim planlama ve kalite tarafında yapmak istiyorum."
        });

        // --- Bildirimler (sunumda zil ikonunda görünsün) ---
        db.Bildirimler.AddRange(
            new Bildirim { Kullanici = muh1.Kullanici, Baslik = "Staj ilanınıza yeni başvuru", Mesaj = "Burak Demir (4. sınıf) \"Üretim Planlama ve Kalite Stajyeri (Organizasyon Stajı)\" ilanınıza başvurdu. Başvuruyu inceleyip kabul ya da ret veriniz.", Link = "/Sorumlu/Ilanlar", Tarih = DateTime.Now.AddHours(-20) },
            new Bildirim { Kullanici = muh3.Kullanici, Baslik = "Defter günleri onayınızı bekliyor", Mesaj = "Ayşe Koç – Staj 1 (Üretim Stajı) defterinde onay bekleyen günler var.", Link = "/Sorumlu/Defter", Tarih = DateTime.Now.AddHours(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "KPTO'ya yeni başvuru: SGK işe giriş yapılacak", Mesaj = $"Ayşe Koç (233303015) – Staj 2 (Organizasyon Stajı) başlangıcı {aStaj2Baslangic:dd.MM.yyyy}, Anadolu Otomotiv Yan Sanayi A.Ş.", Link = "/Kpto/Panel", Tarih = DateTime.Now.AddDays(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "Yeni staj ücreti dekontu", Mesaj = "Ayşe Koç – Staj 1 (Üretim Stajı) için dekont yükledi.", Link = "/Kpto/Panel/Dekontlar", Tarih = DateTime.Now.AddHours(-5) },
            new Bildirim { Kullanici = ayse.Kullanici, Baslik = "Staj başvurunuz onaylandı", Mesaj = "Staj 2 (Organizasyon Stajı) – Anadolu Otomotiv Yan Sanayi A.Ş. başvurunuz komisyon tarafından onaylandı. Başvurunuz sigorta (SGK) girişi için KPTO'ya gönderildi.", Link = "/Ogrenci/Basvuru", Tarih = DateTime.Now.AddDays(-3) });
        foreach (var uye in new[] { baskan, uye1, uye2 })
        {
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni izin talebi", Mesaj = "Ayşe Koç (233303015) – Staj 1 (Üretim Stajı), Karatay Kalıp ve Pres Sanayi Ltd. Şti.: Mazeret İzni, 1 iş günü.", Link = "/Komisyon/Izinler", Tarih = DateTime.Now.AddHours(-2) });
            db.Bildirimler.Add(new Bildirim { Kullanici = uye.Kullanici, Baslik = "Yeni staj başvurusu", Mesaj = "Can Öztürk (233303033) – Staj 1 (Üretim Stajı), Ege Enerji ve İklimlendirme Sistemleri A.Ş. başvurusunu gönderdi.", Link = "/Komisyon/Basvurular", Tarih = DateTime.Now.AddDays(-3) });
        }

        // --- Duyurular (Bölüm Staj Yönergesi) ---
        var duyuran = baskan.Kullanici;
        db.Duyurular.AddRange(
            new Duyuru { Baslik = "2026-2027 Yaz Stajı Başvuruları", Icerik = "Staj başvuruları Mart ayının ilk haftası başlar ve Nisan ayının son iş günü mesai bitiminde sona erer. Form-2 (Staj Kabul Formu) ve SPAS belgesi sisteme yüklenmelidir; üretim stajında başvurudan bir ay önceki SGK çalışan sayısı dökümü Form-2'ye eklenir. Sonuçlar Mayıs ayının ilk haftası ilan edilir.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-5) },
            new Duyuru { Baslik = "Form-5 Beyan ve Taahhütname", Icerik = "Staj yeri komisyonca kabul edilen öğrenciler, Stajyer Öğrenci Beyan ve Taahhütnamesi'ni (Form-5) Mayıs ayının ikinci haftası içinde teslim eder. Sistemdeki sigorta beyanınız bu formun karşılığıdır.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-4) },
            new Duyuru { Baslik = "Staj Yeri Şartları", Icerik = "Üretim stajı; talaşlı üretim, kaynak, döküm, ısıl işlem, sıcak/soğuk şekillendirme ve montajdan en az üçünü yoğun olarak uygulayan, mühendis/teknik öğretmen dahil en az 5 çalışanı olan bir işletmede yapılır. Organizasyon stajı 20'den fazla personeli ve en az 5 mühendislik fonksiyonu olan bir kuruluşta yapılır. Satış, muhasebe, pazarlama gibi birimlerde yapılan stajlar başarısız sayılır.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-3) },
            new Duyuru { Baslik = "Staj Raporu ve İmalat Resimleri", Icerik = "Rapor Times New Roman 12 punto ve 1,5 satır aralığıyla, edilgen fiillerle yazılır; her staj günü için en az bir sayfa doldurulur. En az 10 farklı parçanın imalat resmi, 1 montaj resmi (A3 veya A2) ve en az 4 operasyonlu 1 operasyon resmi toleranslarıyla birlikte çizilmelidir. Rapor, Form-3 ve Form-4 ile Eylül ayının son haftası içinde teslim edilir.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-2) },
            new Duyuru { Baslik = "Mazeretli Devamsızlık", Icerik = "Staj sırasında mazeretsiz devamsızlık yapılamaz. Mazeretli olarak (rapor, ölüm, düğün, işyeri mazereti vb.) 5 iş gününden fazla devamsızlığı olan öğrencinin stajı başarısız sayılır; izin talepleri sistem üzerinden komisyona yapılır.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-1) },
            new Duyuru { Baslik = "2025-2026 Yaz Stajı Sonuçları Açıklandı", Icerik = "Mülakatları tamamlanan stajların sonuçları öğrenci panelinde görüntülenebilir. Sonuçlara ilandan itibaren 1 hafta içinde itiraz edilebilir.", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 10, 23, 15, 0, 0) });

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

    // Örnek staj defteri günleri: Bölüm Staj Yönergesi'ndeki Üretim Stajı konuları (rapor örneği sayfasında da kullanılır)
    internal static readonly (string Konu, string Detay)[] OrnekGunler =
    [
        ("İşletmenin tanıtımı ve iş güvenliği", "İşletmenin adı, adresi, tarihçesi, çalışma konusu ve teknik/diğer personel sayısı hakkında bilgi aldım. İş sağlığı ve güvenliği eğitimine katıldım; kişisel koruyucu donanımlar ve tezgâh güvenlik kuralları anlatıldı."),
        ("Hammadde temini ve malzeme seçimi", "Hammaddelerin tedarik süreci, çubuk ve levha boyutları, işleme payları ve malzeme kaliteleri incelendi. Ürünler için malzeme seçiminde dikkate alınan mukavemet ve maliyet kriterleri öğrenildi."),
        ("Tezgâh yerleşim planı", "Atölyedeki tezgâhların yerleşim planı çizildi; her tezgâhın kapasitesi ve teknik özellikleri (torna, freze, matkap, taşlama, CNC işleme merkezi) tabloya geçirildi."),
        ("İş akış şeması ve imalat resimleri", "Bir şaft parçasının hangi tezgâhlarda ve hangi sırayla işlendiği incelendi, iş akış şeması çizildi. Parçanın imalat resmi yüzey işleme ve tolerans bilgileriyle bilgisayar ortamında hazırlandı."),
        ("Talaşlı imalat: torna işlemleri", "Üniversal ve CNC torna tezgâhlarında alın tornalama, çap tornalama, kanal ve diş açma işlemleri gözlendi. Kesme hızı, ilerleme ve talaş derinliği seçimi hesaplandı."),
        ("Talaşlı imalat: freze ve CNC işleme", "CNC dik işleme merkezinde bağlama aparatları, takım seçimi ve sıfır noktası tanımlama öğrenildi. Basit bir cep frezeleme programı hazırlanarak simülasyonda kontrol edildi."),
        ("Döküm: model ve maça yapımı", "Döküm modelinin hazırlanması, maça yapımı, maça ve kalıp kumlarının özellikleri incelendi. Kalıplama yöntemleri ve kalıp hazırlama aşamaları uygulamalı olarak izlendi."),
        ("Döküm: ergitme ve döküm teknikleri", "İndüksiyon ocağında ergitme, sıvı metal sıcaklık ölçümü ve kalıba döküm aşamaları gözlendi. Döküm hataları (gaz boşluğu, çekinti) ve önleme yöntemleri araştırıldı."),
        ("Isıl işlemler", "Sertleştirme, normalizasyon ve menevişleme işlemlerinin sıcaklık-zaman çevrimleri incelendi. Isıl işlem sonrası sertlik ölçümü yapıldı ve sonuçlar rapora işlendi."),
        ("Plastik şekillendirme ve pres işleri", "Sac kesme, bükme ve derin çekme kalıplarının çalışma prensibi incelendi. Pres kapasitesi ve kalıp ayarları hakkında bilgi alındı."),
        ("Kaynak ve çelik konstrüksiyon", "MIG/MAG ve TIG kaynak yöntemleri, kaynak ağzı hazırlığı ve kaynak parametreleri incelendi. Bir şasi parçasının kaynaklı birleştirme sırası ve fikstürü gözlendi."),
        ("Montaj hattı", "Ürünün montaj hattındaki iş istasyonları ve montaj sırası incelendi. Bir alt montajın montaj resmi montaj numaraları ve parça listesiyle çizildi."),
        ("Ölçme aletleri ve kalite kontrol", "Kumpas, mikrometre, komparatör ve mastarların kullanımı ile kalibrasyonları öğrenildi. Bir parti parçada ölçüm yapılarak kontrol formu dolduruldu."),
        ("Malzeme muayenesi", "Gelen malzemenin sertifika kontrolü, sertlik ve çekme deneyi sonuçlarının değerlendirilmesi incelendi. Uygunsuz malzeme için uygulanan prosedür öğrenildi."),
        ("Tezgâh bakımı", "Tezgâhların günlük, haftalık, aylık ve yıllık bakım planları ve bakım kartları incelendi. Bir torna tezgâhının periyodik bakımına katılındı."),
        ("Özel aparatlar ve yardımcı takımlar", "Seri üretimde kullanılan bağlama aparatları, delme şablonları ve özel kesici takımlar incelendi. Bir delme aparatının imalat resmi çizildi."),
        ("Operasyon resmi hazırlama", "Dört farklı operasyondan oluşan bir parçanın operasyon resmi hazırlandı; her operasyon için bağlama, takım ve ölçü bilgileri gösterildi."),
        ("Boyutlandırma hesapları", "Bir mil parçası için mukavemet ve makine elemanları hesapları yapıldı; seçilen çap ve malzemenin uygunluğu kontrol edildi."),
        ("Yeni imalat teknolojileri", "İşletmede kullanılan robotlu kaynak hücresi ve lazer kesim tezgâhı incelendi. Bu teknolojilerin verimlilik ve kaliteye etkisi araştırıldı."),
        ("Staj değerlendirmesi", "Staj süresince yapılan çalışmalar sorumlu mühendise sunuldu. İmalat ve montaj resimleri kontrol ettirildi, staj değerlendirme görüşmesi tamamlandı."),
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

            // Staja gelinen günler için Rapor İç Sayfa şablonuyla hazırlanmış (örnek) sayfa dosyası
            KayitliDosya? sayfa = null;
            if (!gelmedi)
                sayfa = await dosyalar.KaydetAsync(DemoPdf.Olustur(
                    "STAJ RAPORU - Sayfa " + gunNo,
                    "T.C. Selcuk Universitesi Teknoloji Fakultesi Makine Muhendisligi Bolumu",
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
