using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;
using StajOtomasyonu.Web.Services;

namespace StajOtomasyonu.Web.Data;

// Veritabanı boşsa sunum için örnek kullanıcı, firma, başvuru ve evrakları ekler.
// Tüm demo hesapların şifresi: Staj123!
public static class DemoVeriYukleyici
{
    public const string DemoSifre = "Staj123!";

    private const string BolumBaskaniEmail = "bolum.baskani@selcuk.edu.tr";
    private const string KptoEmail = "kpto@selcuk.edu.tr";

    public static async Task YukleAsync(StajDbContext db, DosyaServisi dosyalar, EImzaServisi eImza)
    {
        var hasher = new PasswordHasher<Kullanici>();
        Kullanici K(string email, Rol rol, string ad, string soyad, string? tel = null)
        {
            var k = new Kullanici { Email = email, Rol = rol, Ad = ad, Soyad = soyad, Telefon = tel };
            k.SifreHash = hasher.HashPassword(k, DemoSifre);
            return k;
        }
        // Bölüm başkanlığı birim hesabıdır (KPTO gibi): kişi adı tutulmaz
        Kullanici BolumBaskani() => K(BolumBaskaniEmail, Rol.BolumBaskani, BolumBaskaniFormViewModel.BirimAdi, "", "0332 223 00 01");

        if (await db.Kullanicilar.AnyAsync())
        {
            // Bölüm başkanı rolü sonradan eklendi: daha önce kurulmuş demo veritabanlarına da hesabı ekle.
            // Yalnızca demo komisyon başkanının bulunduğu (demo) veritabanında çalışır.
            if (await db.Kullanicilar.AnyAsync(k => k.Email == "onur.inan@selcuk.edu.tr")
                && !await db.Kullanicilar.AnyAsync(k => k.Rol == Rol.BolumBaskani || k.Email == BolumBaskaniEmail))
            {
                db.Kullanicilar.Add(BolumBaskani());
                await db.SaveChangesAsync();
            }
            // Demo bölüm başkanı ve KPTO hesapları önceden kişi adlarıyla açılmıştı; birim adlarına çevrilir
            foreach (var (email, birim) in new[] { (BolumBaskaniEmail, BolumBaskaniFormViewModel.BirimAdi), (KptoEmail, "KPTO") })
            {
                var hesap = await db.Kullanicilar.FirstOrDefaultAsync(k => k.Email == email && (k.Ad != birim || k.Soyad != ""));
                if (hesap is null) continue;
                hesap.Ad = birim;
                hesap.Soyad = "";
                await db.SaveChangesAsync();
            }
            await EskiSekreterHesabiniKaldirAsync(db);
            // Sigorta beyanı sonradan eklendi: demo öğrencilerinin mevcut başvurularına örnek beyan verilir
            string[] demoOgrenciler = ["233301047", "233301012"];
            await db.StajBasvurulari.Where(b => b.SigortaBeyani == null && demoOgrenciler.Contains(b.Ogrenci.OgrenciNo))
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.SigortaBeyani, SigortaBeyani.AiledenGssVar));
            // Sigorta işlemleri KPTO'ya geçmeden önce oluşan demo bildirimleri
            await db.Bildirimler.Where(b => b.Mesaj.Contains("fakülte sekreterliği tarafından"))
                .ExecuteUpdateAsync(s => s.SetProperty(b => b.Mesaj, b => b.Mesaj.Replace("fakülte sekreterliği tarafından", "KPTO tarafından")));
            await GuzDonemiTarihleriniDuzeltAsync(db);
            await MezunOgrencileriEkleAsync(db, dosyalar, eImza);
            await DemoIslemGecmisi.EkleAsync(db);
            return;
        }

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        var tatiller = (await db.ResmiTatiller.Select(t => t.Tarih).ToListAsync()).ToHashSet();
        var tipler = await db.EvrakTipleri.ToDictionaryAsync(t => t.Kod);

        // --- Dönemler ---
        var yaz2026 = new AkademikDonem
        {
            AkademikYil = "2025-2026", DonemTipi = DonemTipi.Yaz,
            BaslangicTarihi = new(2026, 6, 15), BitisTarihi = new(2026, 9, 18),
            BasvuruSonTarihi = new(2026, 5, 22), EvrakSonTarihi = new(2026, 6, 5), RaporSonTarihi = new(2026, 9, 30), AktifMi = false
        };
        var guz2026 = new AkademikDonem
        {
            AkademikYil = "2026-2027", DonemTipi = DonemTipi.Guz,
            BaslangicTarihi = new(2026, 9, 21), BitisTarihi = GuzBitis,
            BasvuruSonTarihi = new(2026, 12, 18), EvrakSonTarihi = new(2026, 12, 25), RaporSonTarihi = GuzRaporSon, AktifMi = true
        };
        var yaz2027 = new AkademikDonem
        {
            AkademikYil = "2026-2027", DonemTipi = DonemTipi.Yaz,
            BaslangicTarihi = new(2027, 6, 14), BitisTarihi = new(2027, 9, 17),
            BasvuruSonTarihi = new(2027, 5, 21), EvrakSonTarihi = new(2027, 6, 4), RaporSonTarihi = new(2027, 9, 30), AktifMi = true
        };
        db.AkademikDonemler.AddRange(yaz2026, guz2026, yaz2027);

        // --- KPTO: tüm sigorta işlemleri (SGK işe giriş / işten ayrılış) ve staj ücreti dekontları ---
        // Kişi adı yerine birim adı gösterilir (soyad boş)
        var kpto = K(KptoEmail, Rol.Kpto, "KPTO", "", "0332 223 00 10");
        db.Kullanicilar.Add(kpto);

        // --- Bölüm başkanı: tüm sistemi salt okunur izler ---
        db.Kullanicilar.Add(BolumBaskani());

        // --- Bölüm Staj Komisyonu (bölümde ayrı sekreter yoktur; yönetim işlerini de komisyon yapar) ---
        var baskan = new KomisyonUyesi { Kullanici = K("onur.inan@selcuk.edu.tr", Rol.Komisyon, "Onur", "İnan"), Unvan = "Doç. Dr.", Gorev = KomisyonGorevi.Baskan };
        var uye = new KomisyonUyesi { Kullanici = K("yusuf.eryesil@selcuk.edu.tr", Rol.Komisyon, "Yusuf", "Eryeşil"), Unvan = "Arş. Gör.", Gorev = KomisyonGorevi.Uye };
        db.KomisyonUyeleri.AddRange(baskan, uye);

        // --- Firmalar (kurgusal; Selçuk Üniversitesi Bilgi İşlem dışında) ---
        var konyaYazilim = new Firma
        {
            FirmaAdi = "Konya Yazılım Teknolojileri A.Ş.", FaaliyetAlani = FaaliyetAlani.Yazilim, Sektor = "Kurumsal Yazılım",
            Adres = "Selçuklu Teknokent, Selçuklu", Sehir = "Konya", Telefon = "0332 111 11 11", Eposta = "ik@konyayazilim.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Bilgisayar mühendisi istihdam eden yazılım kurumu."
        };
        var baskentBilisim = new Firma
        {
            FirmaAdi = "Başkent Bilişim Teknolojileri A.Ş.", FaaliyetAlani = FaaliyetAlani.Yazilim, Sektor = "Kamu ve Savunma Yazılımları",
            Adres = "ODTÜ Teknokent, Çankaya", Sehir = "Ankara", Telefon = "0312 222 22 22", Eposta = "staj@baskentbilisim.example",
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Yazılım geliştirme ve siber güvenlik birimleri var; sorumlu mühendisler bilgisayar mühendisi."
        };
        var egeAg = new Firma
        {
            FirmaAdi = "Ege Ağ ve Siber Güvenlik Ltd. Şti.", FaaliyetAlani = FaaliyetAlani.Ag, Sektor = "Ağ ve Güvenlik",
            Adres = "İzmir Teknoloji Geliştirme Bölgesi, Urla", Sehir = "İzmir", Telefon = "0232 333 33 33", Eposta = "info@egeag.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var bogaziciBulut = new Firma
        {
            FirmaAdi = "Boğaziçi Veri ve Bulut Hizmetleri A.Ş.", FaaliyetAlani = FaaliyetAlani.Yazilim, Sektor = "Bulut ve Veri Merkezi",
            Adres = "Maslak, Sarıyer", Sehir = "İstanbul", Telefon = "0212 444 44 44", Eposta = "kariyer@bogazicibulut.example",
            OnayDurumu = FirmaOnayDurumu.Uygun
        };
        var uludagElektronik = new Firma
        {
            FirmaAdi = "Uludağ Gömülü Sistemler ve Elektronik", FaaliyetAlani = FaaliyetAlani.Donanim, Sektor = "Gömülü Sistemler",
            Adres = "Nilüfer Organize Sanayi Bölgesi", Sehir = "Bursa", Telefon = "0224 555 55 55", Eposta = "iletisim@uludagelektronik.example",
            OnayDurumu = FirmaOnayDurumu.Beklemede // komisyonun firma uygunluk kararını sunumda göstermek için
        };
        var suBilgiIslem = new Firma
        {
            FirmaAdi = "Selçuk Üniversitesi Bilgi İşlem Daire Başkanlığı", FaaliyetAlani = FaaliyetAlani.BilgiIslem, Sektor = "Üniversite Bilgi İşlem",
            Adres = "Alaeddin Keykubat Yerleşkesi, Selçuklu", Sehir = "Konya", KurumTuru = KurumTuru.Universite,
            OnayDurumu = FirmaOnayDurumu.Uygun, OnayAciklamasi = "Üniversite kurumu: stajlardan yalnızca biri burada yapılabilir."
        };
        db.Firmalar.AddRange(konyaYazilim, baskentBilisim, egeAg, bogaziciBulut, uludagElektronik, suBilgiIslem);

        // --- İş yeri sorumluları ---
        var muh1 = new IsyeriSorumlusu { Kullanici = K("muhendis@konyayazilim.example", Rol.IsyeriSorumlusu, "Burak", "Öztürk", "0532 000 00 01"), Firma = konyaYazilim, Unvan = "Yazılım Takım Lideri", MezuniyetBolumu = MezuniyetBolumu.BilgisayarMuhendisligi, MezunUniversite = "Selçuk Üniversitesi", MezuniyetYili = 2014 };
        var muh2 = new IsyeriSorumlusu { Kullanici = K("muhendis@baskentbilisim.example", Rol.IsyeriSorumlusu, "Elif", "Şahin", "0532 000 00 02"), Firma = baskentBilisim, Unvan = "Kıdemli Yazılım Mühendisi", MezuniyetBolumu = MezuniyetBolumu.BilgisayarMuhendisligi, MezunUniversite = "Orta Doğu Teknik Üniversitesi", MezuniyetYili = 2017 };
        db.IsyeriSorumlulari.AddRange(muh1, muh2);

        // --- Öğrenciler ---
        // E-posta adresi öğrenci numarasından üretilir (numara@ogr.selcuk.edu.tr).
        // T.C. Kimlik No'lar gerçek değildir; algoritmaya uygun üretilmiş örnek numaralardır.
        Ogrenci O(string ad, string soyad, string no, string tcknIlk9, byte sinif, byte yariyil) =>
            new() { Kullanici = K(Dogrulama.OgrenciEpostasi(no), Rol.Ogrenci, ad, soyad, "0555 000 00 00"), OgrenciNo = no, TCKN = Dogrulama.TcknTamamla(tcknIlk9), Sinif = sinif, TamamlananYariyil = yariyil };

        var merve = O("Merve", "Biçer", "233301047", "100000007", 4, 6);
        var emre = O("Emre", "Yıldız", "233301012", "100000001", 4, 6);
        db.Ogrenciler.AddRange(merve, emre);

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
            var icerik = DemoPdf.Olustur(tip.Ad, "Selcuk Universitesi Bilgisayar Muhendisligi", $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})",
                $"Kurum: {b.Firma.FirmaAdi}", $"Staj: {b.StajAsamasi} / {b.BaslangicTarihi:dd.MM.yyyy} - {b.BitisTarihi:dd.MM.yyyy}", "", "Bu belge sunum icin uretilmis ornek bir dosyadir.");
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

        // 1) Merve Biçer (233301047): 3. sınıfın yazında (2025-2026 yaz) Staj 1'i tamamladı, BAŞARILI; tüm günler e-imzalı.
        //    Staj 2 başvurusunu sunumda canlı olarak yapabilir (aynı firmada farklı departman ya da başka bir firma).
        var mStaj1 = Basvuru(merve, konyaYazilim, muh1, yaz2026, StajAsamasi.Staj1, StajDonemiTipi.YazTatili, "Yazılım Geliştirme", new(2026, 7, 6), BasvuruDurumu.Basarili);
        mStaj1.KabulEdilenGunSayisi = 20;
        mStaj1.SonucIlanTarihi = new DateTime(2026, 9, 30, 15, 0, 0);
        mStaj1.MulakatTarihi = new DateTime(2026, 9, 28, 14, 0, 0);
        mStaj1.MulakatYeri = "Bilgisayar Mühendisliği Toplantı Salonu";
        await DefterDoldurAsync(dosyalar, mStaj1, tatiller, bugun, onayli: true);
        mStaj1.IsyeriDegerlendirmesi = new IsyeriDegerlendirmesi { Sorumlu = muh1, IseIlgiVeIstek = 5, Sorumluluk = 5, MeslekiBilgi = 5, CalismaHizi = 4, IletisimVeUyum = 5, DevamDuzeni = 5, DevamYeterliMi = true, GenelSonuc = IsyeriSonucu.Basarili, Gorus = "Ekibe hızla uyum sağladı; verilen görevleri titizlikle ve zamanında tamamladı.", DegerlendirmeTarihi = new DateTime(2026, 8, 3, 16, 0, 0) };
        mStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve evraklar uygun.", KararTarihi = new DateTime(2026, 5, 28) });
        mStaj1.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = KararSonucu.Basarili, KabulEdilenGun = 20, MulakatTarihi = mStaj1.MulakatTarihi, Gerekce = "Rapor ve mülakat başarılı.", KararTarihi = mStaj1.SonucIlanTarihi.Value });
        foreach (var kod in new[] { EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Sgk, EvrakKodlari.Rapor, EvrakKodlari.Dekont })
            await Evrak(mStaj1, kod, merve.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod is EvrakKodlari.Form2 or EvrakKodlari.Rapor);

        // 2) Emre Yıldız (233301012): Staj 1 ve Staj 2'yi ARKA ARKAYA, aynı firmada FARKLI departmanlarda yapıyor.
        //    Staj 1 devam ediyor (son günler iş yeri sorumlusunun onayını bekliyor); Staj 2, Staj 1'in bittiği günün
        //    ertesi iş günü başlayacak; komisyonca onaylanıp KPTO'ya gönderildi, SGK girişi KPTO'da bekliyor.
        //    Staj 1'in ilk ayının staj ücreti dekontu KPTO'nun kontrolünü bekliyor.
        var eBaslangic = bugun.AddDays(-12);
        while (eBaslangic.DayOfWeek != DayOfWeek.Monday) eBaslangic = eBaslangic.AddDays(-1);
        var eStaj1 = Basvuru(emre, baskentBilisim, muh2, guz2026, StajAsamasi.Staj1, StajDonemiTipi.DersDonemi, "Yazılım Geliştirme", eBaslangic, BasvuruDurumu.DevamEdiyor);
        eStaj1.Kararlar.Add(new KomisyonKarari { Uye = uye, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj yeri ve evraklar uygun.", KararTarihi = eBaslangic.AddDays(-30).ToDateTime(new TimeOnly(14, 0)) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript, EvrakKodlari.Sgk })
            await Evrak(eStaj1, kod, emre.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        // Emre ve Merve iş yerinden staj ücreti aldıklarını bildirdi; dekontlarını yüklediler
        eStaj1.UcretAliyorMu = true;
        eStaj1.UcretBeyanTarihi = eBaslangic.AddDays(1).ToDateTime(new TimeOnly(9, 0));
        mStaj1.UcretAliyorMu = true;
        mStaj1.UcretBeyanTarihi = new DateTime(2026, 7, 7, 9, 0, 0);
        await Evrak(eStaj1, EvrakKodlari.Dekont, emre.Kullanici, EvrakDurumu.Bekliyor);
        await DefterDoldurAsync(dosyalar, eStaj1, tatiller, bugun, onayli: false);

        var eStaj2Baslangic = eStaj1.BitisTarihi.AddDays(1);
        while (!IsGunuHesaplayici.IsGunuMu(eStaj2Baslangic, false, tatiller)) eStaj2Baslangic = eStaj2Baslangic.AddDays(1);
        var eStaj2 = Basvuru(emre, baskentBilisim, muh2, guz2026, StajAsamasi.Staj2, StajDonemiTipi.DersDonemi, "Siber Güvenlik", eStaj2Baslangic, BasvuruDurumu.KomisyonOnayladi);
        eStaj2.OlusturmaTarihi = eBaslangic.AddDays(-10).ToDateTime(new TimeOnly(10, 0));
        eStaj2.GonderimTarihi = eBaslangic.AddDays(-9).ToDateTime(new TimeOnly(10, 0));
        eStaj2.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi, Gerekce = "Staj 1 ile arka arkaya; aynı kurumda farklı departman (Siber Güvenlik).", KararTarihi = DateTime.Now.AddDays(-3) });
        foreach (var kod in new[] { EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Transkript })
            await Evrak(eStaj2, kod, emre.Kullanici, EvrakDurumu.Onaylandi, asilTeslim: kod == EvrakKodlari.Form2);
        // Onaydan sonra yapılan düzenleme: komisyon ve KPTO "Düzenlendi" olarak görür
        eStaj2.Duzenlemeler.Add(new BasvuruDuzenlemesi
        {
            Kullanici = emre.Kullanici, Durum = BasvuruDurumu.KomisyonOnayladi, Tarih = DateTime.Now.AddDays(-1),
            Degisiklikler = "Departman: Bilgi Güvenliği → Siber Güvenlik"
        });

        // SGK: Merve'nin girişi ve çıkışı yapıldı; Emre'nin Staj 1 girişi yapıldı, Staj 2 girişi bekliyor
        foreach (var b in new[] { mStaj1, eStaj1 })
        {
            b.SgkGirisTarihi = b.BaslangicTarihi;
            b.SgkGirisKayitTarihi = b.BaslangicTarihi.AddDays(-3).ToDateTime(new TimeOnly(11, 0));
            b.SgkGirisYapan = kpto;
        }
        mStaj1.SgkCikisTarihi = mStaj1.BitisTarihi;
        mStaj1.SgkCikisKayitTarihi = mStaj1.BitisTarihi.AddDays(2).ToDateTime(new TimeOnly(11, 0));
        mStaj1.SgkCikisYapan = kpto;

        db.StajBasvurulari.AddRange(mStaj1, eStaj1, eStaj2);

        // --- Firma havuzu: iş yeri sorumlularının yayınladığı staj ilanları ---
        var devopsIlani = new StajIlani
        {
            Firma = baskentBilisim, Sorumlu = muh2, Baslik = "DevOps / Bulut Altyapı Stajyeri", Departman = "DevOps ve Altyapı",
            FaaliyetAlani = FaaliyetAlani.Yazilim, StajTuru = StajTuru.Zorunlu, Kontenjan = 2, SonBasvuruTarihi = new(2027, 4, 30),
            IletisimEposta = "staj@baskentbilisim.example", OlusturmaTarihi = DateTime.Now.AddDays(-3),
            Aciklama = "Docker, CI/CD hatları ve Linux sunucu yönetimi üzerinde çalışma. Zorunlu staj için uygundur; temel Linux komutlarını bilmek gerekir."
        };
        db.StajIlanlari.AddRange(
            new StajIlani
            {
                Firma = konyaYazilim, Sorumlu = muh1, Baslik = "Backend Geliştirme Stajyeri (.NET)", Departman = "Yazılım Geliştirme",
                FaaliyetAlani = FaaliyetAlani.Yazilim, Kontenjan = 3, BaslangicTarihi = new(2027, 6, 21), SonBasvuruTarihi = new(2027, 4, 30),
                IletisimEposta = "ik@konyayazilim.example", OlusturmaTarihi = DateTime.Now.AddDays(-6),
                Aciklama = "ASP.NET Core ile REST API geliştirme, Entity Framework ile veritabanı işlemleri ve birim testi yazımı. C# ve SQL temel bilgisi beklenir; Git kullanmış olmak tercih sebebidir."
            },
            devopsIlani);

        // Merve, Staj 2 için Başkent Bilişim'in DevOps ilanına başvurdu; Elif Şahin'in kararını bekliyor
        db.IlanBasvurulari.Add(new IlanBasvurusu
        {
            Ilan = devopsIlani, Ogrenci = merve, BasvuruTarihi = DateTime.Now.AddHours(-20),
            Not = "Staj 1'imi Konya Yazılım'da backend ekibinde tamamladım. Docker ve Linux ile kişisel projelerimde çalıştım; Staj 2'mi DevOps alanında yapmak istiyorum."
        });

        // --- Bildirimler (sunumda zil ikonunda görünsün) ---
        db.Bildirimler.AddRange(
            new Bildirim { Kullanici = muh2.Kullanici, Baslik = "Staj ilanınıza yeni başvuru", Mesaj = "Merve Biçer (4. sınıf) \"DevOps / Bulut Altyapı Stajyeri\" ilanınıza başvurdu. Başvuruyu inceleyip kabul ya da ret veriniz.", Link = "/Sorumlu/Ilanlar", Tarih = DateTime.Now.AddHours(-20) },
            new Bildirim { Kullanici = muh2.Kullanici, Baslik = "Defter günleri onayınızı bekliyor", Mesaj = "Emre Yıldız – Staj 1 defterinde onay bekleyen günler var.", Link = "/Sorumlu/Defter", Tarih = DateTime.Now.AddHours(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "KPTO'ya yeni başvuru: SGK işe giriş yapılacak", Mesaj = $"Emre Yıldız (233301012) – Staj 2 başlangıcı {eStaj2Baslangic:dd.MM.yyyy}, Başkent Bilişim Teknolojileri A.Ş.", Link = "/Kpto/Panel", Tarih = DateTime.Now.AddDays(-3) },
            new Bildirim { Kullanici = kpto, Baslik = "KPTO'ya gönderilen başvuru düzenlendi", Mesaj = "Emre Yıldız (233301012) – Staj 2, Başkent Bilişim Teknolojileri A.Ş.: Departman: Bilgi Güvenliği → Siber Güvenlik", Link = "/Kpto/Panel?sekme=giris", Tarih = DateTime.Now.AddDays(-1) },
            new Bildirim { Kullanici = kpto, Baslik = "Yeni staj ücreti dekontu", Mesaj = "Emre Yıldız – Staj 1 için dekont yükledi.", Link = "/Kpto/Panel/Dekontlar", Tarih = DateTime.Now.AddHours(-5) },
            new Bildirim { Kullanici = emre.Kullanici, Baslik = "Staj başvurunuz onaylandı", Mesaj = "Staj 2 – Başkent Bilişim Teknolojileri A.Ş. başvurunuz komisyon tarafından onaylandı. Başvurunuz sigorta (SGK) girişi için KPTO'ya gönderildi.", Link = "/Ogrenci/Basvuru", Tarih = DateTime.Now.AddDays(-3) });

        var duyuran = baskan.Kullanici;
        db.Duyurular.AddRange(
            new Duyuru { Baslik = "2026-2027 Yaz Dönemi Staj Başvuruları", Icerik = "Staj kabul formları ve SPAS belgeleri en geç 21 Mayıs 2027 tarihine kadar sisteme yüklenmeli, ıslak imzalı asıl nüshalar staj komisyonuna teslim edilmelidir.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-5) },
            new Duyuru { Baslik = "2025-2026 Yaz Stajı Sonuçları Açıklandı", Icerik = "Değerlendirmesi tamamlanan stajların sonuçları öğrenci panelinde görüntülenebilir. İtirazlar ilandan itibaren 7 gün içinde sistem üzerinden yapılabilir.", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 10, 2, 15, 0, 0) },
            new Duyuru { Baslik = "Staj Defteri e-İmza ile Onaylanıyor", Icerik = "Staj defterinin her günü için Rapor Sayfası şablonuyla hazırlanan sayfa PDF olarak sisteme yüklenir ve kısa bir günlük özet yazılır. İş yeri sorumlusu her günü e-postasına gelen doğrulama koduyla e-imzalayarak onaylar; onaylar rapor çıktısındaki kod ile doğrulanabilir.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-1) },
            new Duyuru { Baslik = "Hastalık ve İzin Günleri Stajın Sonuna Eklenir", Icerik = "Staj sırasında hastalık (sağlık raporu) veya mazeret nedeniyle gidemediğiniz günleri başvuru sayfanızdaki \"İzin Bildir\" bölümünden bildiriniz. İzinli iş günleri stajınızın sonuna eklenir; komisyon, iş yeri sorumlunuz ve KPTO otomatik olarak bilgilendirilir.", OlusturanKullanici = duyuran, YayinTarihi = DateTime.Now.AddDays(-2) },
            new Duyuru { Baslik = "Staj Raporu Yazım Kuralları", Icerik = "Staj raporu Arial 12 punto, iki yana hizalı, paragraf girintisiz ve tek satır aralıklı olmalıdır. Her staj günü için en az bir sayfa yazılmalı, tüm sayfalar iş yeri sorumlusuna imzalatılıp kaşelenmelidir.", OlusturanKullanici = duyuran, YayinTarihi = new DateTime(2026, 6, 1, 9, 0, 0) });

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

        await MezunOgrencileriEkleAsync(db, dosyalar, eImza);
        await DemoIslemGecmisi.EkleAsync(db);
    }

    // Mezun öğrenci örnekleri (sunum: mezun erişimi ve geçmiş yılların staj arşivi). İki stajı da BAŞARILI; hesapları salt okunurdur.
    // Daha önce kurulmuş demo veritabanlarına da bir kez eklenir.
    private record MezunStaji(string FirmaAdi, string SorumluEposta, string AkademikYil, string Departman, DateOnly Baslangic, DateTime Mulakat, DateTime Sonuc, string Gorus);
    private record MezunOrnegi(string No, string TcknIlk9, string Ad, string Soyad, string Telefon, DateTime HesapTarihi, DateOnly MezuniyetTarihi,
        MezunStaji Staj1, MezunStaji Staj2);

    private static readonly MezunOrnegi[] MezunOrnekleri =
    [
        // Zeynep Arslan: Staj 1 2024 yazında Konya'da, Staj 2 2025 yazında Ankara'da; 2025'te mezun
        new("223301058", "100000058", "Zeynep", "Arslan", "0555 000 00 58", new DateTime(2023, 10, 2, 10, 0, 0), new DateOnly(2025, 9, 12),
            new("Konya Yazılım Teknolojileri A.Ş.", "muhendis@konyayazilim.example", "2023-2024", "Yazılım Geliştirme", new(2024, 7, 16), new DateTime(2024, 9, 25, 14, 0, 0), new DateTime(2024, 9, 27, 15, 0, 0),
                "Verilen görevleri zamanında ve özenle tamamladı; ekip çalışmasına yatkın."),
            new("Başkent Bilişim Teknolojileri A.Ş.", "muhendis@baskentbilisim.example", "2024-2025", "Siber Güvenlik", new(2025, 6, 16), new DateTime(2025, 8, 27, 14, 0, 0), new DateTime(2025, 8, 29, 15, 0, 0),
                "Güvenlik testlerinde analitik düşünme becerisini gösterdi; raporlarını düzenli hazırladı.")),
        // Ahmet Kaya: 10 yıl önceki kayıt (arşiv örneği). Staj 1 2016 yazında Konya'da, Staj 2 2017 yazında İzmir'de; 2018'de mezun
        new("123301015", "100000015", "Ahmet", "Kaya", "0555 000 00 15", new DateTime(2012, 10, 1, 10, 0, 0), new DateOnly(2018, 6, 29),
            new("Konya Yazılım Teknolojileri A.Ş.", "muhendis@konyayazilim.example", "2015-2016", "Yazılım Geliştirme", new(2016, 7, 11), new DateTime(2016, 9, 21, 14, 0, 0), new DateTime(2016, 9, 23, 15, 0, 0),
                "Masaüstü uygulama geliştirmede istekliydi; verilen işleri titizlikle tamamladı."),
            new(EgeAg, EgeSorumluEposta, "2016-2017", "Ağ ve Sistem Yönetimi", new(2017, 8, 7), new DateTime(2017, 9, 20, 14, 0, 0), new DateTime(2017, 9, 22, 15, 0, 0),
                "Sunucu ve ağ altyapısı işlerinde sorumluluk aldı; dokümantasyonu düzenliydi.")),
    ];

    // Ahmet Kaya'nın Staj 2'si Ege Ağ ve Siber Güvenlik'te (İzmir), bu kurumun sorumlusu Mehmet Demir ile yapılmıştır
    private const string EgeAg = "Ege Ağ ve Siber Güvenlik Ltd. Şti.";
    private const string EgeSorumluEposta = "muhendis@egeag.example";

    private static async Task MezunOgrencileriEkleAsync(StajDbContext db, DosyaServisi dosyalar, EImzaServisi eImza)
    {
        await EgeSorumlusuEkleAsync(db);
        await AhmetinEskiStaj2KaydiniKaldirAsync(db);
        foreach (var m in MezunOrnekleri)
            await MezunOgrenciEkleAsync(db, dosyalar, eImza, m);
    }

    // Ege Ağ ve Siber Güvenlik'e iş yeri sorumlusu (demo veritabanında, bir kez)
    private static async Task EgeSorumlusuEkleAsync(StajDbContext db)
    {
        var ege = await db.Firmalar.FirstOrDefaultAsync(f => f.FirmaAdi == EgeAg);
        if (ege is null || await db.Kullanicilar.AnyAsync(k => k.Email == EgeSorumluEposta)) return;
        var k = new Kullanici { Email = EgeSorumluEposta, Rol = Rol.IsyeriSorumlusu, Ad = "Mehmet", Soyad = "Demir", Telefon = "0532 000 00 03" };
        k.SifreHash = new PasswordHasher<Kullanici>().HashPassword(k, DemoSifre);
        db.IsyeriSorumlulari.Add(new IsyeriSorumlusu
        {
            Kullanici = k, Firma = ege, Unvan = "Ağ ve Sistem Yöneticisi", MezuniyetBolumu = MezuniyetBolumu.BilgisayarMuhendisligi,
            MezunUniversite = "Ege Üniversitesi", MezuniyetYili = 2010
        });
        await db.SaveChangesAsync();
    }

    // Ahmet Kaya ilk sürümde Staj 2'yi Başkent Bilişim'de yapmış olarak eklenmişti. Bu demo kayıt bir kez kaldırılır ve
    // öğrenci Staj 2'si Ege Ağ'da olacak şekilde yeniden eklenir. Yalnızca o eski demo kaydı varsa çalışır.
    private static async Task AhmetinEskiStaj2KaydiniKaldirAsync(StajDbContext db)
    {
        var ahmet = await db.Ogrenciler.Include(o => o.Kullanici)
            .Include(o => o.Basvurular).ThenInclude(b => b.DefterGunleri)
            .Include(o => o.Basvurular).ThenInclude(b => b.IsyeriDegerlendirmesi)
            .FirstOrDefaultAsync(o => o.OgrenciNo == "123301015" && o.MezunMu
                && o.Basvurular.Any(b => b.StajAsamasi == StajAsamasi.Staj2 && b.Firma.FirmaAdi == "Başkent Bilişim Teknolojileri A.Ş."));
        if (ahmet is null) return;

        var imzalar = ahmet.Basvurular.SelectMany(b => b.DefterGunleri.Select(g => g.ImzaID))
            .Concat(ahmet.Basvurular.Select(b => b.IsyeriDegerlendirmesi?.ImzaID))
            .OfType<int>().ToList();
        try
        {
            // Başvuruya bağlı evrak, defter, karar ve Form 4 kayıtları başvuruyla birlikte silinir (cascade).
            // SaveChanges tek işlemdir: biri başarısız olursa hiçbiri silinmez.
            db.StajBasvurulari.RemoveRange(ahmet.Basvurular);
            db.Ogrenciler.Remove(ahmet);
            db.Kullanicilar.Remove(ahmet.Kullanici);
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Demo kaydına başka veri bağlanmışsa olduğu gibi bırakılır
            db.ChangeTracker.Clear();
            return;
        }
        // Silinen günlerin ve Form 4'ün e-imza kayıtları
        await db.ElektronikImzalar.Where(i => imzalar.Contains(i.ImzaID)).ExecuteDeleteAsync();
    }

    private static async Task MezunOgrenciEkleAsync(StajDbContext db, DosyaServisi dosyalar, EImzaServisi eImza, MezunOrnegi m)
    {
        var MezunOgrenciNo = m.No;
        if (await db.Ogrenciler.AnyAsync(o => o.OgrenciNo == MezunOgrenciNo)) return;
        var email = Dogrulama.OgrenciEpostasi(MezunOgrenciNo);
        var tckn = Dogrulama.TcknTamamla(m.TcknIlk9);
        if (await db.Kullanicilar.AnyAsync(k => k.Email == email) || await db.Ogrenciler.AnyAsync(o => o.TCKN == tckn)) return;

        // Yalnızca demo veritabanında: demo firmaları, sorumluları, komisyon ve KPTO hesapları bulunmalı
        var firma1 = await db.Firmalar.FirstOrDefaultAsync(f => f.FirmaAdi == m.Staj1.FirmaAdi);
        var firma2 = await db.Firmalar.FirstOrDefaultAsync(f => f.FirmaAdi == m.Staj2.FirmaAdi);
        var sorumlu1 = await db.IsyeriSorumlulari.Include(s => s.Kullanici).FirstOrDefaultAsync(s => s.Kullanici.Email == m.Staj1.SorumluEposta);
        var sorumlu2 = await db.IsyeriSorumlulari.Include(s => s.Kullanici).FirstOrDefaultAsync(s => s.Kullanici.Email == m.Staj2.SorumluEposta);
        var baskan = await db.KomisyonUyeleri.FirstOrDefaultAsync(u => u.Kullanici.Email == "onur.inan@selcuk.edu.tr");
        var uye = await db.KomisyonUyeleri.FirstOrDefaultAsync(u => u.Kullanici.Email == "yusuf.eryesil@selcuk.edu.tr");
        var kpto = await db.Kullanicilar.FirstOrDefaultAsync(k => k.Email == KptoEmail);
        if (firma1 is null || firma2 is null || sorumlu1 is null || sorumlu2 is null || baskan is null || uye is null || kpto is null) return;

        var tatiller = (await db.ResmiTatiller.Select(t => t.Tarih).ToListAsync()).ToHashSet();
        var tipler = await db.EvrakTipleri.ToDictionaryAsync(t => t.Kod);
        var bugun = DateOnly.FromDateTime(DateTime.Today);

        async Task<AkademikDonem> DonemAsync(string yil, int takvimYili) =>
            await db.AkademikDonemler.FirstOrDefaultAsync(d => d.AkademikYil == yil && d.DonemTipi == DonemTipi.Yaz)
            ?? new AkademikDonem
            {
                AkademikYil = yil, DonemTipi = DonemTipi.Yaz,
                BaslangicTarihi = new(takvimYili, 6, 15), BitisTarihi = new(takvimYili, 9, 19),
                BasvuruSonTarihi = new(takvimYili, 5, 24), EvrakSonTarihi = new(takvimYili, 6, 7), RaporSonTarihi = new(takvimYili, 9, 30), AktifMi = false
            };
        var donem1 = await DonemAsync(m.Staj1.AkademikYil, m.Staj1.Baslangic.Year);
        var donem2 = await DonemAsync(m.Staj2.AkademikYil, m.Staj2.Baslangic.Year);

        var kullanici = new Kullanici { Email = email, Rol = Rol.Ogrenci, Ad = m.Ad, Soyad = m.Soyad, Telefon = m.Telefon,
            OlusturmaTarihi = m.HesapTarihi };
        kullanici.SifreHash = new PasswordHasher<Kullanici>().HashPassword(kullanici, DemoSifre);
        var mezun = new Ogrenci
        {
            Kullanici = kullanici, OgrenciNo = MezunOgrenciNo, TCKN = tckn, Sinif = 4, TamamlananYariyil = 8,
            MezunMu = true, MezuniyetTarihi = m.MezuniyetTarihi
        };
        db.Ogrenciler.Add(mezun);

        StajBasvurusu Staj(Firma f, IsyeriSorumlusu s, AkademikDonem d, StajAsamasi a, string departman, DateOnly baslangic)
        {
            var bitis = IsGunuHesaplayici.BitisTarihiHesapla(baslangic, 20, false, tatiller);
            return new StajBasvurusu
            {
                Ogrenci = mezun, Firma = f, Sorumlu = s, Donem = d, StajAsamasi = a, StajTuru = StajTuru.Zorunlu,
                SigortaBeyani = SigortaBeyani.AiledenGssVar, StajDonemiTipi = StajDonemiTipi.YazTatili,
                Departman = departman, BaslangicTarihi = baslangic, BitisTarihi = bitis,
                ToplamIsGunu = IsGunuHesaplayici.IsGunuSay(baslangic, bitis, false, tatiller),
                Durum = BasvuruDurumu.Basarili, KabulEdilenGunSayisi = 20,
                OlusturmaTarihi = baslangic.AddDays(-45).ToDateTime(new TimeOnly(10, 0)),
                GonderimTarihi = baslangic.AddDays(-40).ToDateTime(new TimeOnly(10, 0)),
                SgkGirisTarihi = baslangic, SgkGirisKayitTarihi = baslangic.AddDays(-3).ToDateTime(new TimeOnly(11, 0)), SgkGirisYapan = kpto,
                SgkCikisTarihi = bitis, SgkCikisKayitTarihi = bitis.AddDays(2).ToDateTime(new TimeOnly(11, 0)), SgkCikisYapan = kpto
            };
        }

        var staj1 = Staj(firma1, sorumlu1, donem1, StajAsamasi.Staj1, m.Staj1.Departman, m.Staj1.Baslangic);
        var staj2 = Staj(firma2, sorumlu2, donem2, StajAsamasi.Staj2, m.Staj2.Departman, m.Staj2.Baslangic);
        var sonuclar = new[]
        {
            (Staj: staj1, Sorumlu: staj1.Sorumlu!, m.Staj1.Mulakat, m.Staj1.Sonuc, m.Staj1.Gorus),
            (Staj: staj2, Sorumlu: staj2.Sorumlu!, m.Staj2.Mulakat, m.Staj2.Sonuc, m.Staj2.Gorus),
        };
        foreach (var (b, s, mulakat, sonuc, gorus) in sonuclar)
        {
            b.MulakatTarihi = mulakat;
            b.MulakatYeri = "Bilgisayar Mühendisliği Toplantı Salonu";
            b.SonucIlanTarihi = sonuc;
            await DefterDoldurAsync(dosyalar, b, tatiller, bugun, onayli: true);
            b.IsyeriDegerlendirmesi = new IsyeriDegerlendirmesi
            {
                Sorumlu = s, IseIlgiVeIstek = 5, Sorumluluk = 5, MeslekiBilgi = 4, CalismaHizi = 5, IletisimVeUyum = 5, DevamDuzeni = 5,
                DevamYeterliMi = true, GenelSonuc = IsyeriSonucu.Basarili, Gorus = gorus,
                DegerlendirmeTarihi = b.BitisTarihi.ToDateTime(new TimeOnly(16, 0))
            };
            b.Kararlar.Add(new KomisyonKarari { Uye = uye, KararAsamasi = KararAsamasi.BasvuruOnayi, Sonuc = KararSonucu.Onaylandi,
                Gerekce = "Staj yeri ve evraklar uygun.", KararTarihi = b.BaslangicTarihi.AddDays(-25).ToDateTime(new TimeOnly(11, 0)) });
            b.Kararlar.Add(new KomisyonKarari { Uye = baskan, KararAsamasi = KararAsamasi.FinalDegerlendirme, Sonuc = KararSonucu.Basarili,
                KabulEdilenGun = 20, MulakatTarihi = mulakat, Gerekce = "Rapor ve mülakat başarılı.", KararTarihi = sonuc });

            foreach (var kod in new[] { EvrakKodlari.Form1, EvrakKodlari.Form2, EvrakKodlari.Spas, EvrakKodlari.Sgk, EvrakKodlari.Rapor })
            {
                var tip = tipler[kod];
                var icerik = DemoPdf.Olustur(tip.Ad, "Selcuk Universitesi Bilgisayar Muhendisligi", $"Ogrenci: {m.Ad} {m.Soyad} ({MezunOgrenciNo})",
                    $"Kurum: {b.Firma.FirmaAdi}", $"Staj: {b.StajAsamasi} / {b.BaslangicTarihi:dd.MM.yyyy} - {b.BitisTarihi:dd.MM.yyyy}", "", "Bu belge sunum icin uretilmis ornek bir dosyadir.");
                var dosya = await dosyalar.KaydetAsync(icerik, "basvurular/demo", $"{kod.ToLowerInvariant()}-{MezunOgrenciNo}-{b.StajAsamasi.ToString().ToLowerInvariant()}.pdf");
                var tarih = b.GonderimTarihi!.Value.AddDays(-1);
                var asil = kod is EvrakKodlari.Form2 or EvrakKodlari.Rapor;
                b.Evraklar.Add(new StajEvraki
                {
                    EvrakTipi = tip, DosyaAdi = dosya.DosyaAdi, DosyaYolu = dosya.DosyaYolu, DosyaBoyutu = dosya.Boyut, IcerikTipi = dosya.IcerikTipi,
                    YukleyenKullanici = kullanici, YuklenmeTarihi = tarih, Durum = EvrakDurumu.Onaylandi, IncelemeTarihi = tarih.AddDays(3),
                    AsilTeslimAlindiMi = asil, AsilTeslimTarihi = asil ? tarih.AddDays(2) : null
                });
            }
        }
        db.StajBasvurulari.AddRange(staj1, staj2);
        await db.SaveChangesAsync();

        // Onaylı defter günleri ve Form 4'ler, sorumlunun onay tarihiyle e-imzalanır (kodu sorumlu kodudur)
        int[] idler = [staj1.BasvuruID, staj2.BasvuruID];
        foreach (var g in await db.StajDefteriGunleri.Include(g => g.Basvuru).ThenInclude(b => b.Sorumlu)
                     .Where(g => idler.Contains(g.BasvuruID) && g.SorumluOnayi == GunOnayDurumu.Onaylandi).ToListAsync())
        {
            var s = g.Basvuru.Sorumlu!;
            g.Imza = eImza.Imzala(ImzaBelgeTuru.DefterGunu, g.GunID, s.SorumluID, s.KullaniciID, eImza.DefterGunuOzeti(g), "127.0.0.1", "Demo verisi", g.OnayTarihi);
            g.OnayTarihi = g.Imza.ImzaTarihi;
        }
        foreach (var d in await db.IsyeriDegerlendirmeleri.Include(x => x.Sorumlu).Where(x => idler.Contains(x.BasvuruID)).ToListAsync())
            d.Imza = eImza.Imzala(ImzaBelgeTuru.IsyeriDegerlendirmesi, d.DegerlendirmeID, d.SorumluID, d.Sorumlu.KullaniciID, EImzaServisi.Form4Ozeti(d), "127.0.0.1", "Demo verisi", d.DegerlendirmeTarihi);
        await db.SaveChangesAsync();
    }

    // Rapor örneği sayfasında da kullanılır
    internal static readonly (string Konu, string Detay)[] OrnekGunler =
    [
        ("İş yeri tanıtımı ve oryantasyon", "Şirketin organizasyon yapısı, birimleri, çalışan sayısı ve ürettiği yazılım ürünleri hakkında bilgi aldım. İş güvenliği ve bilgi güvenliği kuralları anlatıldı; bilgisayarıma kurumsal e-posta ve VPN erişimi tanımlandı."),
        ("Geliştirme ortamının kurulumu", "Visual Studio, .NET SDK, SQL Server ve Git kurulumlarını yaptım. Şirketin kod standartları dokümanını okudum ve örnek projeyi yerel ortamda derleyip çalıştırdım."),
        ("Sürüm kontrolü (Git) iş akışı", "Ekibin kullandığı dal (branch) stratejisini öğrendim. Kendi dalımı açarak küçük bir düzeltme yaptım, commit mesajı kurallarına uygun şekilde gönderip birleştirme isteği (pull request) oluşturdum."),
        ("Proje mimarisinin incelenmesi", "Katmanlı mimarideki sunum, iş ve veri erişim katmanlarını inceledim. Bağımlılık enjeksiyonu ile servislerin nasıl kaydedildiğini ve kullanıldığını kod üzerinde takip ettim."),
        ("Veritabanı şemasının incelenmesi", "Projenin veritabanındaki ana tabloları, birincil/yabancı anahtar ilişkilerini ve indeksleri inceledim. Entity Framework migration yapısını öğrenerek yeni bir alan ekleyen örnek migration hazırladım."),
        ("REST API uç noktası geliştirme", "Müşteri listesini sayfalama ve filtreleme ile döndüren bir API uç noktası yazdım. İstek doğrulama, hata kodları ve Swagger dokümantasyonu üzerinde çalıştım."),
        ("Birim testleri yazma", "xUnit ile servis katmanındaki metotlar için birim testleri yazdım. Sahte (mock) nesnelerle veritabanı bağımlılığını izole etmeyi öğrendim; kod kapsama oranını raporladım."),
        ("Kod inceleme (code review) süreci", "Ekip arkadaşlarımın birleştirme isteklerini inceledim ve yorumlar yazdım. Kendi kodum için gelen geri bildirimlere göre isimlendirme ve hata yönetimi düzeltmeleri yaptım."),
        ("Hata kayıtlarının analizi", "Canlı sistemdeki hata loglarını inceleyerek sık görülen bir null referans hatasının kaynağını buldum. Hatayı yeniden üreten bir test yazıp düzeltmeyi uyguladım."),
        ("Ön yüz bileşeni geliştirme", "Raporlama ekranı için tablo ve filtre bileşeni geliştirdim. Duyarlı (responsive) tasarım ve erişilebilirlik kurallarına dikkat ettim."),
        ("Yetkilendirme modülü", "Rol tabanlı yetkilendirmenin nasıl çalıştığını inceledim. Yeni bir rol için yetki tanımlarını ekleyip ilgili sayfaların erişim kontrollerini test ettim."),
        ("Performans iyileştirme", "Yavaş çalışan bir sorguyu yürütme planı üzerinden analiz ettim. Eksik indeksi ekleyip gereksiz veri çekimini kaldırarak sorgu süresini önemli ölçüde kısalttım."),
        ("CI/CD hattının incelenmesi", "Otomatik derleme, test ve dağıtım adımlarını içeren hattı inceledim. Testlerin başarısız olması durumunda dağıtımın nasıl durdurulduğunu gözlemledim."),
        ("Docker ile konteynerleştirme", "Uygulama için Dockerfile ve docker-compose dosyası hazırladım. Veritabanı ve uygulamayı birlikte konteynerlerde çalıştırıp ortam değişkenleriyle yapılandırdım."),
        ("Loglama ve izleme altyapısı", "Yapısal loglama kütüphanesi ile log seviyelerini ve log içeriklerini düzenledim. İzleme panelinde istek sürelerini ve hata oranlarını takip etmeyi öğrendim."),
        ("Müşteri talebinin analizi", "Yeni bir müşteri talebi için analiz toplantısına katıldım. Gereksinimleri kullanıcı hikâyelerine dönüştürüp iş tahminleri yapılmasına katkı sağladım."),
        ("Raporlama ekranı geliştirme", "Aylık satış raporu ekranının arka uç sorgularını ve Excel çıktısını geliştirdim. Tarih aralığı ve kategori filtrelerini ekleyip test ettim."),
        ("Entegrasyon testleri", "API uç noktaları için test veritabanı kullanan entegrasyon testleri yazdım. Testlerin her çalışmada temiz bir veriyle başlaması için kurulum adımlarını düzenledim."),
        ("Teknik dokümantasyon hazırlama", "Geliştirdiğim modüller için kurulum, kullanım ve API dokümantasyonu hazırladım. Diyagramlarla veri akışını açıkladım."),
        ("Staj değerlendirmesi ve sunum", "Staj boyunca yaptığım çalışmaları ekibe sundum. Sorumlu mühendisimle staj değerlendirmesi yaptık ve geliştirmem gereken konular hakkında geri bildirim aldım."),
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
                    "T.C. Selcuk Universitesi Teknoloji Fakultesi Bilgisayar Muhendisligi Bolumu",
                    $"Ogrenci: {b.Ogrenci.Kullanici.AdSoyad} ({b.Ogrenci.OgrenciNo})   Tarih: {tarih:dd.MM.yyyy}",
                    $"Calisma konusu: {konu}", "",
                    "(Ornek rapor sayfasi - ogrenci bu sayfayi Rapor Sayfasi sablonuyla en az bir sayfa",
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

    // Demo 2026-2027 Güz dönemi ilk sürümde staj aralığı 22.01.2027'de bitecek şekilde açılmıştı; son başvuru (18.12.2026)
    // ve 4 hafta kuralıyla en erken başlangıç 15.01.2027 olduğundan döneme 20 günlük staj sığmıyordu. Staj bitişi 26.02.2027'ye,
    // rapor son teslimi 12.03.2027'ye alınır. Yalnızca tarihler hâlâ ilk sürümdeki gibiyse (komisyon değiştirmediyse) çalışır.
    private static readonly DateOnly GuzBitis = new(2027, 2, 26), GuzRaporSon = new(2027, 3, 12);

    private static Task GuzDonemiTarihleriniDuzeltAsync(StajDbContext db) =>
        db.AkademikDonemler
            .Where(d => d.AkademikYil == "2026-2027" && d.DonemTipi == DonemTipi.Guz && d.BaslangicTarihi == new DateOnly(2026, 9, 21)
                        && d.BitisTarihi == new DateOnly(2027, 1, 22) && d.BasvuruSonTarihi == new DateOnly(2026, 12, 18) && d.RaporSonTarihi == new DateOnly(2027, 2, 26))
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.BitisTarihi, GuzBitis).SetProperty(d => d.RaporSonTarihi, GuzRaporSon));

    // Bölüm sekreteri rolü kaldırıldı: eski demo veritabanlarında kalan pasif sekreter hesabı (ör. sekreter@selcuk.edu.tr)
    // duyuruların yazarı ve komisyon listesinde görünmesin diye silinir; duyuruları komisyon başkanına aktarılır.
    private static async Task EskiSekreterHesabiniKaldirAsync(StajDbContext db)
    {
        var sekreter = await db.Kullanicilar.Include(k => k.KomisyonUyesi)
            .FirstOrDefaultAsync(k => k.Email == "sekreter@selcuk.edu.tr" && !k.AktifMi);
        var baskan = await db.Kullanicilar.FirstOrDefaultAsync(k => k.Email == "onur.inan@selcuk.edu.tr");
        if (sekreter is null || baskan is null) return;
        if (sekreter.KomisyonUyesi is not null && await db.KomisyonKararlari.AnyAsync(x => x.UyeID == sekreter.KomisyonUyesi.UyeID))
            return;

        await db.Duyurular.Where(d => d.OlusturanKullaniciID == sekreter.KullaniciID)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.OlusturanKullaniciID, baskan.KullaniciID));
        await db.Bildirimler.Where(b => b.KullaniciID == sekreter.KullaniciID).ExecuteDeleteAsync();
        try
        {
            if (sekreter.KomisyonUyesi is not null) db.KomisyonUyeleri.Remove(sekreter.KomisyonUyesi);
            db.Kullanicilar.Remove(sekreter);
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // Hesaba bağlı başka kayıt varsa (ör. yüklediği evrak) dokunulmaz
            db.ChangeTracker.Clear();
        }
    }
}
