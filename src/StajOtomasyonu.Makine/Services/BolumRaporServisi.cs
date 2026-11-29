using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;
using StajOtomasyonu.Web.Infrastructure;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;
using StajOtomasyonu.Web.Models.ViewModels;

namespace StajOtomasyonu.Web.Services;

// Bölüm başkanı panelinin raporları: genel bakış, staj yerleri, komisyon üyeleri, işyeri sorumluları ve SGK takibi.
// Tüm sorgular salt okunurdur. Yıl filtresi boşsa tüm akademik yıllar sayılır.
public class BolumRaporServisi(StajDbContext db, AyarServisi ayarServisi, IstatistikServisi istatistik)
{
    private static DateOnly Bugun => DateOnly.FromDateTime(DateTime.Today);

    // Komisyonun "bekliyor" sayılacağı süreler (gün)
    private const int IncelemeUyariGun = 7;
    private const int DegerlendirmeUyariGun = 14;
    private const int DefterOnayUyariGun = 7;

    public Task<List<string>> YillarAsync() =>
        db.AkademikDonemler.Select(d => d.AkademikYil).Distinct().OrderByDescending(y => y).ToListAsync();

    private IQueryable<StajBasvurusu> Basvurular(string? yil)
    {
        var q = db.StajBasvurulari.Where(b => b.Durum != BasvuruDurumu.Taslak);
        if (!string.IsNullOrWhiteSpace(yil)) q = q.Where(b => b.Donem.AkademikYil == yil);
        return q;
    }

    private static double? Ortalama(IEnumerable<double> degerler)
    {
        var l = degerler.ToList();
        return l.Count == 0 ? null : l.Average();
    }

    // ---------------- Genel bakış ----------------

    public async Task<BolumPanelViewModel> PanelAsync(string? yil)
    {
        var ayar = await ayarServisi.GetirAsync();
        var bugun = Bugun;
        var ist = await istatistik.IstatistikAsync(yil);
        var mezuniyet = await istatistik.MezuniyetAsync(null, null, null);
        var kayitlar = await Basvurular(yil).Select(b => new { b.Durum, b.StajAsamasi }).ToListAsync();

        // SGK ve bekleyen işler yıl filtresinden bağımsızdır: bugünkü iş yükünü gösterir
        var girisDurumlari = SgkKurallari.GirisGerekenDurumlar;
        var sgk = await db.StajBasvurulari.Include(b => b.Firma)
            .Where(b => !b.Firma.YurtDisiMi && ((b.SgkGirisTarihi == null && girisDurumlari.Contains(b.Durum)) || (b.SgkGirisTarihi != null && b.SgkCikisTarihi == null)))
            .AsNoTracking().ToListAsync();
        var sgkGiris = sgk.Where(SgkKurallari.GirisBekliyorMu).ToList();
        var sgkCikis = sgk.Where(SgkKurallari.CikisBekliyorMu).ToList();

        var dikkat = new List<(int BasvuruID, string Neden, int Gun, bool Kritik)>();
        foreach (var b in sgkGiris.Where(b => SgkKurallari.GirisSonGunu(b) < bugun))
            dikkat.Add((b.BasvuruID, "SGK işe girişi yapılmadı, staj başladı", bugun.DayNumber - SgkKurallari.GirisSonGunu(b).DayNumber, true));
        foreach (var b in sgkCikis.Where(b => SgkKurallari.CikisSonGunu(b, ayar.SgkCikisSuresiGun) < bugun))
            dikkat.Add((b.BasvuruID, "SGK işten ayrılış süresi geçti", bugun.DayNumber - SgkKurallari.CikisSonGunu(b, ayar.SgkCikisSuresiGun).DayNumber, true));

        var simdi = DateTime.Now;
        var incelenecek = await db.StajBasvurulari.Where(b => b.Durum == BasvuruDurumu.Gonderildi)
            .Select(b => new { b.BasvuruID, b.GonderimTarihi }).ToListAsync();
        foreach (var b in incelenecek.Where(b => b.GonderimTarihi is DateTime t && (simdi - t).TotalDays >= IncelemeUyariGun))
        {
            var gun = (int)(simdi - b.GonderimTarihi!.Value).TotalDays;
            dikkat.Add((b.BasvuruID, "Başvuru komisyon incelemesi bekliyor", gun, gun >= 2 * IncelemeUyariGun));
        }

        var degerlendirme = await db.StajBasvurulari.Where(b => SorguUzantilari.DegerlendirmeDurumlari.Contains(b.Durum))
            .Select(b => new
            {
                b.BasvuruID,
                Teslim = b.Evraklar.Where(e => e.EvrakTipi.Kod == EvrakKodlari.Rapor).Max(e => (DateTime?)e.YuklenmeTarihi) ?? b.GuncellemeTarihi
            }).ToListAsync();
        foreach (var b in degerlendirme.Where(b => b.Teslim is DateTime t && (simdi - t).TotalDays >= DegerlendirmeUyariGun))
        {
            var gun = (int)(simdi - b.Teslim!.Value).TotalDays;
            dikkat.Add((b.BasvuruID, "Rapor teslim edildi, değerlendirme bekliyor", gun, gun >= 2 * DegerlendirmeUyariGun));
        }

        var itirazlar = await db.Itirazlar.Where(i => i.Durum == ItirazDurumu.Bekliyor).Select(i => new { i.BasvuruID, i.ItirazTarihi }).ToListAsync();
        foreach (var i in itirazlar)
        {
            var gun = (int)(simdi - i.ItirazTarihi).TotalDays;
            dikkat.Add((i.BasvuruID, "İtiraz sonuçlandırılmadı", gun, gun >= 7));
        }

        var bekleyenGunler = await db.StajDefteriGunleri.Where(g => g.SorumluOnayi == GunOnayDurumu.Bekliyor)
            .Select(g => new { g.BasvuruID, g.OlusturmaTarihi }).ToListAsync();
        foreach (var g in bekleyenGunler.Where(g => (simdi - g.OlusturmaTarihi).TotalDays >= DefterOnayUyariGun).GroupBy(g => g.BasvuruID))
        {
            var gun = (int)(simdi - g.Min(x => x.OlusturmaTarihi)).TotalDays;
            dikkat.Add((g.Key, $"{g.Count()} defter günü işyeri sorumlusu onayı bekliyor", gun, gun >= 2 * DefterOnayUyariGun));
        }

        var ids = dikkat.Select(d => d.BasvuruID).Distinct().ToList();
        var satirlar = await db.StajBasvurulari.Where(b => ids.Contains(b.BasvuruID)).SatiraDonustur().ToDictionaryAsync(s => s.BasvuruID);

        return new BolumPanelViewModel
        {
            Yil = yil,
            Yillar = ist.Yillar,
            Genel = ist.Genel,
            Donemler = ist.Donemler,
            ToplamOgrenci = mezuniyet.ToplamOgrenci,
            MezuniyetUygun = mezuniyet.UygunSayisi,
            StajdaOlan = kayitlar.Count(k => k.Durum == BasvuruDurumu.DevamEdiyor),
            ToplamBasvuru = kayitlar.Count,
            FirmaSayisi = ist.FirmaSayisi,
            OnayBekleyenFirma = await db.Firmalar.CountAsync(f => f.OnayDurumu == FirmaOnayDurumu.Beklemede),
            IncelenecekBasvuru = incelenecek.Count,
            DegerlendirmeBekleyen = degerlendirme.Count,
            BekleyenItiraz = itirazlar.Count,
            OnayBekleyenDefterGunu = bekleyenGunler.Count,
            SgkGirisBekleyen = sgkGiris.Count,
            SgkCikisBekleyen = sgkCikis.Count,
            SgkGeciken = dikkat.Count(d => d.Neden.StartsWith("SGK")),
            DurumDagilimi = kayitlar.GroupBy(k => k.Durum).OrderBy(g => g.Key)
                .Select(g => new SayimSatiri(g.Key.GorunenAd(), g.Count())).ToList(),
            Asamalar = Enum.GetValues<StajAsamasi>()
                .Select(a => IstatistikServisi.Ozet(a.GorunenAd(), kayitlar.Where(k => k.StajAsamasi == a).Select(k => k.Durum))).ToList(),
            Dikkat = dikkat.Where(d => satirlar.ContainsKey(d.BasvuruID))
                .OrderByDescending(d => d.Kritik).ThenByDescending(d => d.Gun)
                .Select(d => new DikkatSatiri(satirlar[d.BasvuruID], d.Neden, d.Gun, d.Kritik)).ToList(),
        };
    }

    // ---------------- Staj yerleri (firmalar) ----------------

    public async Task<List<FirmaRaporSatiri>> FirmaSatirlariAsync(string? yil, int? firmaId = null)
    {
        var firmalar = await db.Firmalar.Where(f => firmaId == null || f.FirmaID == firmaId)
            .Select(f => new { f.FirmaID, f.FirmaAdi, f.Sehir, f.FaaliyetAlani, f.OnayDurumu, f.YurtDisiMi, f.UniversiteKurumuMu, SorumluSayisi = f.Sorumlular.Count })
            .AsNoTracking().ToListAsync();
        var stajlar = (await Basvurular(yil).Where(b => firmaId == null || b.FirmaID == firmaId)
            .Select(b => new { b.FirmaID, b.Durum, b.UcretAliyorMu, Puan = PuanIfadesi(b.IsyeriDegerlendirmesi) })
            .ToListAsync()).ToLookup(s => s.FirmaID);

        return firmalar.Select(f =>
        {
            var s = stajlar[f.FirmaID].ToList();
            return new FirmaRaporSatiri(f.FirmaID, f.FirmaAdi, f.Sehir, f.FaaliyetAlani, f.OnayDurumu, f.YurtDisiMi, f.UniversiteKurumuMu,
                f.SorumluSayisi,
                s.Count(x => IstatistikServisi.StajaBaslamis.Contains(x.Durum)),
                s.Count(x => x.Durum == BasvuruDurumu.DevamEdiyor),
                IstatistikServisi.Ozet(f.FirmaAdi, s.Select(x => x.Durum)),
                Ortalama(s.Where(x => x.Puan != null).Select(x => x.Puan!.Value)),
                s.Count(x => x.UcretAliyorMu == true));
        }).ToList();
    }

    // Form 4'teki sekiz ölçütün ortalaması (1-5). Sorgunun en dış Select'inde çağrıldığı için EF bunu bellekte çalıştırır.
    private static double? PuanIfadesi(IsyeriDegerlendirmesi? d) => d is null ? null :
        (d.IseIlgiVeIstek + d.Sorumluluk + d.MeslekiBilgi + d.CalismaHizi + d.IletisimVeUyum + d.DevamDuzeni + d.KurumKurallarinaUyum + d.KisilerArasiUyum) / 8.0;

    public async Task<FirmaRaporViewModel> FirmaRaporuAsync(string? yil, string? arama, FirmaOnayDurumu? onay, FaaliyetAlani? alan, string? siralama)
    {
        var satirlar = await FirmaSatirlariAsync(yil);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            satirlar = satirlar.Where(s => s.FirmaAdi.Contains(a, StringComparison.CurrentCultureIgnoreCase) || s.Sehir.Contains(a, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }
        if (onay is FirmaOnayDurumu o) satirlar = satirlar.Where(s => s.Onay == o).ToList();
        if (alan is FaaliyetAlani fa) satirlar = satirlar.Where(s => s.Alan == fa).ToList();

        siralama = siralama is "basari" or "puan" or "ad" ? siralama : "stajyer";
        satirlar = siralama switch
        {
            "basari" => satirlar.OrderByDescending(s => s.Basari.BasariOrani ?? -1).ThenByDescending(s => s.Basari.Sonuclanan).ToList(),
            "puan" => satirlar.OrderByDescending(s => s.OrtalamaPuan ?? -1).ThenByDescending(s => s.StajyerSayisi).ToList(),
            "ad" => satirlar.OrderBy(s => s.FirmaAdi).ToList(),
            _ => satirlar.OrderByDescending(s => s.StajyerSayisi).ThenBy(s => s.FirmaAdi).ToList(),
        };

        return new FirmaRaporViewModel
        {
            Yil = yil, Yillar = await YillarAsync(), Arama = arama, Onay = onay, Alan = alan, Siralama = siralama, Satirlar = satirlar
        };
    }

    public async Task<FirmaDetayViewModel?> FirmaDetayAsync(int id, string? yil)
    {
        var firma = await db.Firmalar.AsNoTracking().FirstOrDefaultAsync(f => f.FirmaID == id);
        if (firma is null) return null;

        var dq = db.IsyeriDegerlendirmeleri.Where(d => d.Basvuru.FirmaID == id && d.Basvuru.Durum != BasvuruDurumu.Taslak);
        if (!string.IsNullOrWhiteSpace(yil)) dq = dq.Where(d => d.Basvuru.Donem.AkademikYil == yil);
        var degerlendirmeler = await dq.AsNoTracking().ToListAsync();

        return new FirmaDetayViewModel
        {
            Firma = firma,
            Ozet = (await FirmaSatirlariAsync(yil, id)).Single(),
            Sorumlular = await SorumluSatirlariAsync(yil, id),
            Puanlar = PuanOrtalamalari(degerlendirmeler),
            Stajlar = await Basvurular(yil).Where(b => b.FirmaID == id).OrderByDescending(b => b.BaslangicTarihi).SatiraDonustur().ToListAsync(),
        };
    }

    private static List<PuanOrtalamasi> PuanOrtalamalari(List<IsyeriDegerlendirmesi> d) => d.Count == 0 ? [] :
    [
        new("Alan bilgisi", d.Average(x => x.MeslekiBilgi)),
        new("Motivasyonu", d.Average(x => x.IseIlgiVeIstek)),
        new("Bilgilerini uygulama becerisi", d.Average(x => x.CalismaHizi)),
        new("İnisiyatif kullanabilmesi", d.Average(x => x.IletisimVeUyum)),
        new("Yaptığı işlerin kalitesi", d.Average(x => x.DevamDuzeni)),
        new("Kurum ortamına uygun davranışı", d.Average(x => x.KurumKurallarinaUyum)),
        new("Sorumluluğu", d.Average(x => x.Sorumluluk)),
        new("Kişiler arası ilişkilerindeki uyumluluğu", d.Average(x => x.KisilerArasiUyum)),
    ];

    // ---------------- Komisyon üyeleri ----------------

    public async Task<KomisyonRaporViewModel> KomisyonRaporuAsync(string? yil)
    {
        // Hiç kararı olmayan pasif hesaplar gösterilmez (ör. kaldırılan bölüm sekreteri rolünden kalan, pasif komisyon
        // üyesine çevrilmiş hesaplar). Geçmişte karar vermiş pasif üyeler, kararları raporda kalsın diye listelenir.
        var uyeler = await db.KomisyonUyeleri
            .Where(u => u.Kullanici.AktifMi || u.Kararlar.Any())
            .Select(u => new { u.UyeID, AdSoyad = u.Kullanici.Ad + " " + u.Kullanici.Soyad, u.Unvan, u.Gorev, u.Kullanici.AktifMi, u.Kullanici.SonGirisTarihi })
            .AsNoTracking().ToListAsync();

        var kq = db.KomisyonKararlari.AsQueryable();
        if (!string.IsNullOrWhiteSpace(yil)) kq = kq.Where(k => k.Basvuru.Donem.AkademikYil == yil);
        var kararlar = (await kq.Select(k => new { k.UyeID, k.KararAsamasi, k.Sonuc, k.KararTarihi, k.Basvuru.GonderimTarihi }).ToListAsync())
            .ToLookup(k => k.UyeID);

        var satirlar = uyeler.Select(u =>
        {
            var k = kararlar[u.UyeID].ToList();
            var basvuru = k.Where(x => x.KararAsamasi == KararAsamasi.BasvuruOnayi).ToList();
            var final = k.Where(x => x.KararAsamasi == KararAsamasi.FinalDegerlendirme).ToList();
            var itiraz = k.Where(x => x.KararAsamasi == KararAsamasi.ItirazSonucu).ToList();
            return new KomisyonRaporSatiri(u.UyeID, u.AdSoyad, u.Unvan, u.Gorev, u.AktifMi, u.SonGirisTarihi,
                basvuru.Count,
                basvuru.Count(x => x.Sonuc == KararSonucu.Onaylandi),
                basvuru.Count(x => x.Sonuc == KararSonucu.EvrakEksik),
                basvuru.Count(x => x.Sonuc == KararSonucu.Reddedildi),
                // Gönderimden karara geçen süre: komisyonun başvuruları ne kadar hızlı incelediği
                Ortalama(basvuru.Where(x => x.GonderimTarihi is not null && x.KararTarihi >= x.GonderimTarihi)
                    .Select(x => (x.KararTarihi - x.GonderimTarihi!.Value).TotalDays)),
                final.Count,
                final.Count(x => x.Sonuc == KararSonucu.Basarili),
                final.Count(x => x.Sonuc == KararSonucu.Basarisiz),
                final.Count(x => x.Sonuc == KararSonucu.DuzeltmeIstendi),
                itiraz.Count,
                itiraz.Count(x => x.Sonuc == KararSonucu.ItirazKabul),
                k.Count == 0 ? null : k.Max(x => x.KararTarihi));
        })
        .OrderBy(s => s.Gorev).ThenByDescending(s => s.ToplamKarar)
        .ToList();

        return new KomisyonRaporViewModel { Yil = yil, Yillar = await YillarAsync(), Satirlar = satirlar };
    }

    // ---------------- İşyeri sorumluları ----------------

    public async Task<List<SorumluRaporSatiri>> SorumluSatirlariAsync(string? yil, int? firmaId = null)
    {
        var sorumlular = await db.IsyeriSorumlulari.Where(s => firmaId == null || s.FirmaID == firmaId)
            .Select(s => new
            {
                s.SorumluID, AdSoyad = s.Kullanici.Ad + " " + s.Kullanici.Soyad, s.Unvan, s.FirmaID, s.Firma.FirmaAdi,
                s.MezuniyetBolumu, s.MezunUniversite, s.MezuniyetYili, s.Kullanici.AktifMi
            }).AsNoTracking().ToListAsync();

        var stajlar = (await Basvurular(yil).Where(b => b.SorumluID != null && (firmaId == null || b.FirmaID == firmaId))
            .Select(b => new { SorumluID = b.SorumluID!.Value, b.Durum, Puan = PuanIfadesi(b.IsyeriDegerlendirmesi) })
            .ToListAsync()).ToLookup(s => s.SorumluID);

        var gq = db.StajDefteriGunleri.Where(g => g.Basvuru.SorumluID != null && (firmaId == null || g.Basvuru.FirmaID == firmaId));
        if (!string.IsNullOrWhiteSpace(yil)) gq = gq.Where(g => g.Basvuru.Donem.AkademikYil == yil);
        var gunler = (await gq.Select(g => new { SorumluID = g.Basvuru.SorumluID!.Value, g.SorumluOnayi, g.OlusturmaTarihi, g.OnayTarihi }).ToListAsync())
            .ToLookup(g => g.SorumluID);

        return sorumlular.Select(s =>
        {
            var st = stajlar[s.SorumluID].ToList();
            var g = gunler[s.SorumluID].ToList();
            var universite = string.IsNullOrWhiteSpace(s.MezunUniversite) ? "Üniversite belirtilmedi" : s.MezunUniversite + (s.MezuniyetYili is null ? "" : $" ({s.MezuniyetYili})");
            return new SorumluRaporSatiri(s.SorumluID, s.AdSoyad, s.Unvan, s.FirmaID, s.FirmaAdi, s.MezuniyetBolumu, universite, s.AktifMi,
                st.Count(x => IstatistikServisi.StajaBaslamis.Contains(x.Durum)),
                g.Count(x => x.SorumluOnayi == GunOnayDurumu.Onaylandi),
                g.Count(x => x.SorumluOnayi == GunOnayDurumu.Bekliyor),
                g.Count(x => x.SorumluOnayi == GunOnayDurumu.DuzeltmeIstendi),
                // Öğrencinin günü yazmasından sorumlunun onayına kadar geçen süre
                Ortalama(g.Where(x => x.SorumluOnayi == GunOnayDurumu.Onaylandi && x.OnayTarihi >= x.OlusturmaTarihi)
                    .Select(x => (x.OnayTarihi!.Value - x.OlusturmaTarihi).TotalDays)),
                st.Count(x => x.Puan != null),
                Ortalama(st.Where(x => x.Puan != null).Select(x => x.Puan!.Value)),
                IstatistikServisi.Ozet(s.AdSoyad, st.Select(x => x.Durum)));
        })
        .OrderByDescending(s => s.StajyerSayisi).ThenBy(s => s.AdSoyad)
        .ToList();
    }

    public async Task<SorumluRaporViewModel> SorumluRaporuAsync(string? yil, string? arama)
    {
        var satirlar = await SorumluSatirlariAsync(yil);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            satirlar = satirlar.Where(s => s.AdSoyad.Contains(a, StringComparison.CurrentCultureIgnoreCase) || s.FirmaAdi.Contains(a, StringComparison.CurrentCultureIgnoreCase)).ToList();
        }
        return new SorumluRaporViewModel { Yil = yil, Yillar = await YillarAsync(), Arama = arama, Satirlar = satirlar };
    }

    // ---------------- SGK ----------------

    public async Task<SgkRaporViewModel> SgkRaporuAsync(string? sekme, string? yil, string? arama)
    {
        var ayar = await ayarServisi.GetirAsync();
        var bugun = Bugun;
        var girisDurumlari = SgkKurallari.GirisGerekenDurumlar;
        var baslamis = IstatistikServisi.StajaBaslamis;

        var q = Basvurular(yil);
        if (!string.IsNullOrWhiteSpace(arama))
        {
            var a = arama.Trim();
            q = q.Where(b => (b.Ogrenci.Kullanici.Ad + " " + b.Ogrenci.Kullanici.Soyad).Contains(a) || b.Ogrenci.OgrenciNo.Contains(a)
                             || b.Ogrenci.TCKN.Contains(a) || b.Firma.FirmaAdi.Contains(a));
        }
        var hepsi = await q
            .Where(b => b.SgkGirisTarihi != null || girisDurumlari.Contains(b.Durum) || (b.Firma.YurtDisiMi && baslamis.Contains(b.Durum)))
            .Include(b => b.Ogrenci).ThenInclude(o => o.Kullanici)
            .Include(b => b.Firma).Include(b => b.Donem)
            .Include(b => b.SgkGirisYapan).Include(b => b.SgkCikisYapan)
            .AsSplitQuery().AsNoTracking().ToListAsync();

        var giris = hepsi.Where(SgkKurallari.GirisBekliyorMu)
            .Select(b => { var g = SgkKurallari.GirisSonGunu(b); return new SgkSatiri(b, g, SgkKurallari.Aciliyet(g, bugun, ayar.SgkHatirlatmaGun)); })
            .OrderBy(s => s.SonGun).ToList();
        var cikis = hepsi.Where(SgkKurallari.CikisBekliyorMu)
            .Select(b => { var g = SgkKurallari.CikisSonGunu(b, ayar.SgkCikisSuresiGun); return new SgkSatiri(b, g, SgkKurallari.CikisYapilabilirMi(b, bugun) ? SgkKurallari.Aciliyet(g, bugun, ayar.SgkHatirlatmaGun) : SgkAciliyet.Normal); })
            .OrderBy(s => s.SonGun).ToList();
        var tamamlanan = hepsi.Where(b => b.SgkCikisTarihi != null).OrderByDescending(b => b.SgkCikisKayitTarihi)
            .Select(b => new SgkSatiri(b, null, SgkAciliyet.Normal)).ToList();
        var yurtDisi = hepsi.Where(b => b.Firma.YurtDisiMi).OrderByDescending(b => b.BaslangicTarihi)
            .Select(b => new SgkSatiri(b, null, SgkAciliyet.Normal)).ToList();

        // KPTO performansı: giriş bildirgesi staj başlamadan önce işlenmiş mi?
        var girisli = hepsi.Where(b => b.SgkGirisKayitTarihi is not null).ToList();
        var zamaninda = girisli.Count(b => DateOnly.FromDateTime(b.SgkGirisKayitTarihi!.Value) <= SgkKurallari.GirisSonGunu(b));

        var dq = db.StajEvraklari.Where(e => e.EvrakTipi.Kod == EvrakKodlari.Dekont && e.Durum == EvrakDurumu.Bekliyor);
        if (!string.IsNullOrWhiteSpace(yil)) dq = dq.Where(e => e.Basvuru.Donem.AkademikYil == yil);

        sekme = sekme is "cikis" or "tamamlanan" or "yurtdisi" ? sekme : "giris";
        return new SgkRaporViewModel
        {
            Sekme = sekme, Yil = yil, Yillar = await YillarAsync(), Arama = arama, Bugun = bugun,
            GirisBekleyen = giris.Count, CikisBekleyen = cikis.Count, Tamamlanan = tamamlanan.Count, YurtDisi = yurtDisi.Count,
            Geciken = giris.Count(s => s.Aciliyet == SgkAciliyet.Gecikti) + cikis.Count(s => s.Aciliyet == SgkAciliyet.Gecikti),
            ZamanindaGiris = zamaninda,
            GecGiris = girisli.Count - zamaninda,
            OrtalamaGirisOnceGun = Ortalama(girisli.Select(b => (double)(b.BaslangicTarihi.DayNumber - DateOnly.FromDateTime(b.SgkGirisKayitTarihi!.Value).DayNumber))),
            UcretliStaj = await Basvurular(yil).CountAsync(b => b.UcretAliyorMu == true && b.Durum != BasvuruDurumu.IptalEdildi),
            DekontBekleyen = await dq.CountAsync(),
            Satirlar = sekme switch { "cikis" => cikis, "tamamlanan" => tamamlanan, "yurtdisi" => yurtDisi, _ => giris },
        };
    }

    // ---------------- Öğrenci kartı ----------------

    public async Task<BolumOgrenciDetayViewModel?> OgrenciDetayAsync(int id)
    {
        var o = await db.Ogrenciler
            .Include(x => x.Kullanici)
            .Include(x => x.Basvurular).ThenInclude(b => b.Firma)
            .Include(x => x.Basvurular).ThenInclude(b => b.Donem)
            .Include(x => x.Basvurular).ThenInclude(b => b.Sorumlu).ThenInclude(s => s!.Kullanici)
            .AsSplitQuery().AsNoTracking().FirstOrDefaultAsync(x => x.OgrenciID == id);
        if (o is null) return null;

        var ayar = await ayarServisi.GetirAsync();
        var kayitlar = o.Basvurular.Select(b => new StajKaydi(b.StajAsamasi, b.Durum, b.KabulEdilenGunSayisi, b.ToplamIsGunu, b.OlusturmaTarihi));
        return new BolumOgrenciDetayViewModel { Ogrenci = o, Mezuniyet = MezuniyetHesaplayici.Hesapla(kayitlar, ayar) };
    }

    // ---------------- Excel (.xlsx) ----------------

    private static string YilAdi(string? yil) => string.IsNullOrEmpty(yil) ? "Tüm yıllar" : yil;

    public static byte[] FirmaExcel(FirmaRaporViewModel vm)
    {
        var x = new ExcelTablosu("Staj Yerleri")
            .Aciklama($"Staj Yerleri Başarı Raporu - {YilAdi(vm.Yil)} - {DateTime.Now:dd.MM.yyyy}")
            .Basliklar("Firma", "Şehir", "Faaliyet Alanı", "Uygunluk", "Yurt Dışı", "İşyeri Sorumlusu", "Başvuru", "Stajyer", "Devam Eden",
                "Sonuçlanan", "Başarılı", "Başarısız", "Başarı Oranı (%)", "Form 4 Ortalaması (1-5)", "Ücretli Staj");
        foreach (var f in vm.Satirlar)
            x.Ekle(f.FirmaAdi, f.Sehir, f.Alan.GorunenAd(), f.Onay.GorunenAd(), f.YurtDisi, f.SorumluSayisi,
                f.Basari.Toplam, f.StajyerSayisi, f.DevamEden, f.Basari.Sonuclanan, f.Basari.Basarili, f.Basari.Basarisiz,
                f.Basari.BasariOrani, f.OrtalamaPuan, f.UcretliStaj);
        return x.Olustur();
    }

    public static byte[] KomisyonExcel(KomisyonRaporViewModel vm)
    {
        var x = new ExcelTablosu("Komisyon Kararları")
            .Aciklama($"Komisyon Üyeleri Karar Raporu - {YilAdi(vm.Yil)} - {DateTime.Now:dd.MM.yyyy}")
            .Basliklar("Unvan", "Ad Soyad", "Görev", "Başvuru Kararı", "Onay", "Evrak Eksik", "Ret", "Ort. İnceleme (gün)", "Final Kararı",
                "Başarılı", "Başarısız", "Düzeltme", "Başarı Oranı (%)", "İtiraz Kararı", "İtiraz Kabul", "Son Karar");
        foreach (var k in vm.Satirlar)
            x.Ekle(k.Unvan, k.AdSoyad, k.Gorev.GorunenAd(), k.BasvuruKarari, k.Onay, k.EvrakEksik, k.Ret, k.OrtalamaIncelemeGun,
                k.FinalKarari, k.Basarili, k.Basarisiz, k.Duzeltme, k.BasariOrani, k.ItirazKarari, k.ItirazKabul, k.SonKarar?.Date);
        return x.Olustur();
    }

    public static byte[] SorumluExcel(SorumluRaporViewModel vm)
    {
        var x = new ExcelTablosu("İşyeri Sorumluları")
            .Aciklama($"İşyeri Sorumluları Raporu - {YilAdi(vm.Yil)} - {DateTime.Now:dd.MM.yyyy}")
            .Basliklar("Ad Soyad", "Unvan", "Firma", "Mezuniyet Bölümü", "Üniversite", "Stajyer", "Onaylanan Gün", "Bekleyen Gün", "Düzeltme İstenen Gün",
                "Ort. Onay Süresi (gün)", "Form 4", "Form 4 Ortalaması (1-5)", "Sonuçlanan", "Başarılı", "Başarı Oranı (%)");
        foreach (var s in vm.Satirlar)
            x.Ekle(s.AdSoyad, s.Unvan, s.FirmaAdi, s.Bolum.GorunenAd(), s.Universite, s.StajyerSayisi,
                s.OnaylananGun, s.BekleyenGun, s.DuzeltmeGun, s.OrtalamaOnayGun, s.Form4Sayisi, s.OrtalamaPuan,
                s.Basari.Sonuclanan, s.Basari.Basarili, s.Basari.BasariOrani);
        return x.Olustur();
    }

    public static byte[] SgkExcel(SgkRaporViewModel vm)
    {
        var x = new ExcelTablosu("SGK")
            .Basliklar("Öğrenci No", "Ad Soyad", "T.C. Kimlik No", "Firma", "Aşama", "Dönem", "Staj Başlangıç", "Staj Bitiş", "Durum",
                "SGK Giriş", "Giriş İşlenme", "Belge No", "SGK Çıkış", "Çıkış İşlenme", "Son Gün");
        foreach (var s in vm.Satirlar)
        {
            var b = s.Basvuru;
            x.Ekle(b.Ogrenci.OgrenciNo, b.Ogrenci.Kullanici.AdSoyad, b.Ogrenci.TCKN, b.Firma.FirmaAdi,
                b.StajAsamasi.GorunenAd(), $"{b.Donem.AkademikYil} {b.Donem.DonemTipi.GorunenAd()}",
                b.BaslangicTarihi, b.BitisTarihi, b.Durum.GorunenAd(),
                b.SgkGirisTarihi, b.SgkGirisKayitTarihi, b.SgkBelgeNo, b.SgkCikisTarihi, b.SgkCikisKayitTarihi, s.SonGun);
        }
        return x.Olustur();
    }
}
