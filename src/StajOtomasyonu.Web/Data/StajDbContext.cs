using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Data;

public class StajDbContext(DbContextOptions<StajDbContext> options) : DbContext(options)
{
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Ogrenci> Ogrenciler => Set<Ogrenci>();
    public DbSet<KomisyonUyesi> KomisyonUyeleri => Set<KomisyonUyesi>();
    public DbSet<Firma> Firmalar => Set<Firma>();
    public DbSet<IsyeriSorumlusu> IsyeriSorumlulari => Set<IsyeriSorumlusu>();
    public DbSet<AkademikDonem> AkademikDonemler => Set<AkademikDonem>();
    public DbSet<SistemAyari> SistemAyarlari => Set<SistemAyari>();
    public DbSet<ResmiTatil> ResmiTatiller => Set<ResmiTatil>();
    public DbSet<EvrakTipi> EvrakTipleri => Set<EvrakTipi>();
    public DbSet<StajBasvurusu> StajBasvurulari => Set<StajBasvurusu>();
    public DbSet<StajEvraki> StajEvraklari => Set<StajEvraki>();
    public DbSet<StajDefteriGunu> StajDefteriGunleri => Set<StajDefteriGunu>();
    public DbSet<DefterEki> DefterEkleri => Set<DefterEki>();
    public DbSet<IsyeriDegerlendirmesi> IsyeriDegerlendirmeleri => Set<IsyeriDegerlendirmesi>();
    public DbSet<IsyeriAnketi> IsyeriAnketleri => Set<IsyeriAnketi>();
    public DbSet<KomisyonKarari> KomisyonKararlari => Set<KomisyonKarari>();
    public DbSet<Itiraz> Itirazlar => Set<Itiraz>();
    public DbSet<Duyuru> Duyurular => Set<Duyuru>();
    public DbSet<Bildirim> Bildirimler => Set<Bildirim>();
    public DbSet<Belge> Belgeler => Set<Belge>();
    public DbSet<ElektronikImza> ElektronikImzalar => Set<ElektronikImza>();
    public DbSet<OnayKodu> OnayKodlari => Set<OnayKodu>();
    public DbSet<StajIlani> StajIlanlari => Set<StajIlani>();
    public DbSet<IlanBasvurusu> IlanBasvurulari => Set<IlanBasvurusu>();
    public DbSet<BasvuruDuzenlemesi> BasvuruDuzenlemeleri => Set<BasvuruDuzenlemesi>();
    public DbSet<StajIzni> StajIzinleri => Set<StajIzni>();
    public DbSet<SgkListesi> SgkListeleri => Set<SgkListesi>();
    public DbSet<IslemKaydi> IslemKayitlari => Set<IslemKaydi>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Enum'lar veritabanında sayı yerine okunabilir metin olarak saklanır
        configurationBuilder.Properties<Enum>().HaveConversion<string>().HaveMaxLength(40);
    }

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Kullanici>(e =>
        {
            e.ToTable("Kullanicilar");
            e.HasKey(x => x.KullaniciID);
            e.Property(x => x.Email).HasMaxLength(150).IsRequired();
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.SifreHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.Ad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Soyad).HasMaxLength(50).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20);
            e.Property(x => x.DogrulamaKoduHash).HasMaxLength(500);
            e.Ignore(x => x.AdSoyad);
        });

        b.Entity<Ogrenci>(e =>
        {
            e.ToTable("Ogrenciler", t =>
            {
                t.HasCheckConstraint("CK_Ogrenci_TCKN", "LEN([TCKN]) = 11");
                t.HasCheckConstraint("CK_Ogrenci_Sinif", "[Sinif] BETWEEN 1 AND 6");
            });
            e.HasKey(x => x.OgrenciID);
            e.Property(x => x.OgrenciNo).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.OgrenciNo).IsUnique();
            e.Property(x => x.TCKN).HasColumnType("char(11)").IsRequired();
            e.HasIndex(x => x.TCKN).IsUnique();
            e.HasOne(x => x.Kullanici).WithOne(x => x.Ogrenci).HasForeignKey<Ogrenci>(x => x.KullaniciID);
        });

        b.Entity<KomisyonUyesi>(e =>
        {
            e.ToTable("KomisyonUyeleri");
            e.HasKey(x => x.UyeID);
            e.Property(x => x.Unvan).HasMaxLength(50).IsRequired();
            e.HasOne(x => x.Kullanici).WithOne(x => x.KomisyonUyesi).HasForeignKey<KomisyonUyesi>(x => x.KullaniciID);
        });

        b.Entity<Firma>(e =>
        {
            e.ToTable("Firmalar");
            e.HasKey(x => x.FirmaID);
            e.Property(x => x.FirmaAdi).HasMaxLength(200).IsRequired();
            e.Property(x => x.Sektor).HasMaxLength(100);
            e.Property(x => x.FaaliyetAlaniDiger).HasMaxLength(100);
            e.Property(x => x.Adres).HasMaxLength(500).IsRequired();
            e.Property(x => x.Sehir).HasMaxLength(50).IsRequired();
            e.Property(x => x.Ulke).HasMaxLength(50).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20);
            e.Property(x => x.Eposta).HasMaxLength(150);
            e.Property(x => x.OnayAciklamasi).HasMaxLength(1000);
        });

        b.Entity<IsyeriSorumlusu>(e =>
        {
            e.ToTable("IsyeriSorumlulari");
            e.HasKey(x => x.SorumluID);
            e.Property(x => x.Unvan).HasMaxLength(100);
            e.Property(x => x.MezunUniversite).HasMaxLength(150);
            e.Ignore(x => x.UniversiteOzeti);
            e.HasOne(x => x.Kullanici).WithOne(x => x.IsyeriSorumlusu).HasForeignKey<IsyeriSorumlusu>(x => x.KullaniciID);
            e.HasOne(x => x.Firma).WithMany(x => x.Sorumlular).HasForeignKey(x => x.FirmaID);
        });

        b.Entity<AkademikDonem>(e =>
        {
            e.ToTable("AkademikDonemler");
            e.HasKey(x => x.DonemID);
            e.Property(x => x.AkademikYil).HasMaxLength(9).IsRequired();
            e.HasIndex(x => new { x.AkademikYil, x.DonemTipi }).IsUnique();
            e.Ignore(x => x.Ad);
        });

        b.Entity<SistemAyari>(e =>
        {
            e.ToTable("SistemAyarlari");
            e.HasKey(x => x.Anahtar);
            e.Property(x => x.Anahtar).HasMaxLength(50);
            e.Property(x => x.Deger).HasMaxLength(200).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(300);
        });

        b.Entity<IslemKaydi>(e =>
        {
            e.ToTable("IslemKayitlari");
            e.HasKey(x => x.IslemKaydiID);
            e.Property(x => x.AdSoyad).HasMaxLength(120).IsRequired();
            e.Property(x => x.Eposta).HasMaxLength(150);
            e.Property(x => x.IpAdresi).HasMaxLength(45);
            e.Property(x => x.Islem).HasMaxLength(150).IsRequired();
            e.Property(x => x.Hedef).HasMaxLength(250);
            e.Property(x => x.Kaynak).HasMaxLength(120);
            e.HasIndex(x => x.Tarih);
            e.HasIndex(x => x.BasvuruID);
            e.HasIndex(x => x.KullaniciID);
        });

        b.Entity<ResmiTatil>(e =>
        {
            e.ToTable("ResmiTatiller");
            e.HasKey(x => x.TatilID);
            e.HasIndex(x => x.Tarih).IsUnique();
            e.Property(x => x.Aciklama).HasMaxLength(100).IsRequired();
        });

        b.Entity<EvrakTipi>(e =>
        {
            e.ToTable("EvrakTipleri");
            e.HasKey(x => x.EvrakTipiID);
            e.Property(x => x.Kod).HasMaxLength(20).IsRequired();
            e.HasIndex(x => x.Kod).IsUnique();
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(500);
        });

        b.Entity<StajBasvurusu>(e =>
        {
            e.ToTable("StajBasvurulari", t =>
            {
                t.HasCheckConstraint("CK_Basvuru_Tarih", "[BitisTarihi] >= [BaslangicTarihi]");
                t.HasCheckConstraint("CK_Basvuru_KabulGun", "[KabulEdilenGunSayisi] IS NULL OR [KabulEdilenGunSayisi] BETWEEN 0 AND [ToplamIsGunu]");
                t.HasCheckConstraint("CK_Basvuru_SgkEkGun", "[SgkEkGun] BETWEEN 0 AND 60");
            });
            e.HasKey(x => x.BasvuruID);
            e.Ignore(x => x.DefterGunSayisi);
            e.Property(x => x.Departman).HasMaxLength(100).IsRequired();
            e.Property(x => x.IptalNedeni).HasMaxLength(1000);
            e.Property(x => x.MulakatYeri).HasMaxLength(200);
            e.Property(x => x.SgkBelgeNo).HasMaxLength(50);
            e.Property(x => x.SgkEkGunNedeni).HasMaxLength(300);
            e.HasOne(x => x.SgkGirisYapan).WithMany().HasForeignKey(x => x.SgkGirisYapanKullaniciID);
            e.HasOne(x => x.SgkListesi).WithMany(x => x.Basvurular).HasForeignKey(x => x.SgkListesiID).OnDelete(DeleteBehavior.NoAction);
            e.HasOne(x => x.SgkCikisYapan).WithMany().HasForeignKey(x => x.SgkCikisYapanKullaniciID);
            e.HasOne(x => x.Ogrenci).WithMany(x => x.Basvurular).HasForeignKey(x => x.OgrenciID);
            e.HasOne(x => x.Firma).WithMany(x => x.Basvurular).HasForeignKey(x => x.FirmaID);
            e.HasOne(x => x.Sorumlu).WithMany(x => x.Basvurular).HasForeignKey(x => x.SorumluID);
            e.HasOne(x => x.Donem).WithMany(x => x.Basvurular).HasForeignKey(x => x.DonemID);
            e.HasIndex(x => new { x.DonemID, x.Durum });

            // Bir öğrencinin aynı aşama (Staj 1/Staj 2) için aynı anda tek bir aktif başvurusu olabilir.
            // Reddedilen, iptal edilen veya başarısız olan staj tekrar başvurulabilir.
            e.HasIndex(x => new { x.OgrenciID, x.StajAsamasi })
                .IsUnique()
                .HasFilter("[Durum] <> 'Reddedildi' AND [Durum] <> 'IptalEdildi' AND [Durum] <> 'Basarisiz'")
                .HasDatabaseName("UX_Basvuru_AktifAsama");
        });

        b.Entity<BasvuruDuzenlemesi>(e =>
        {
            e.ToTable("BasvuruDuzenlemeleri");
            e.HasKey(x => x.DuzenlemeID);
            e.Property(x => x.Degisiklikler).HasMaxLength(2000).IsRequired();
            e.HasOne(x => x.Basvuru).WithMany(x => x.Duzenlemeler).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciID);
        });

        b.Entity<SgkListesi>(e =>
        {
            e.ToTable("SgkListeleri");
            e.HasKey(x => x.SgkListesiID);
            e.Property(x => x.DosyaAdi).HasMaxLength(200).IsRequired();
            e.Property(x => x.DosyaYolu).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.GonderenKullanici).WithMany().HasForeignKey(x => x.GonderenKullaniciID).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<StajIzni>(e =>
        {
            e.ToTable("StajIzinleri", t => t.HasCheckConstraint("CK_Izin_Gun", "[GunSayisi] BETWEEN 1 AND 60"));
            e.HasKey(x => x.IzinID);
            e.Property(x => x.Aciklama).HasMaxLength(500).IsRequired();
            e.HasOne(x => x.Basvuru).WithMany(x => x.Izinler).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.KaydedenKullanici).WithMany().HasForeignKey(x => x.KaydedenKullaniciID);
            e.Property(x => x.KararNotu).HasMaxLength(500);
            e.HasOne(x => x.KararVerenKullanici).WithMany().HasForeignKey(x => x.KararVerenKullaniciID).OnDelete(DeleteBehavior.NoAction);
            e.HasIndex(x => x.Durum);
        });

        b.Entity<StajEvraki>(e =>
        {
            e.ToTable("StajEvraklari");
            e.HasKey(x => x.EvrakID);
            e.Property(x => x.DosyaAdi).HasMaxLength(260).IsRequired();
            e.Property(x => x.DosyaYolu).HasMaxLength(500).IsRequired();
            e.Property(x => x.IcerikTipi).HasMaxLength(100).IsRequired();
            e.Property(x => x.RedNedeni).HasMaxLength(1000);
            e.HasOne(x => x.Basvuru).WithMany(x => x.Evraklar).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.EvrakTipi).WithMany(x => x.Evraklar).HasForeignKey(x => x.EvrakTipiID);
            e.HasOne(x => x.YukleyenKullanici).WithMany().HasForeignKey(x => x.YukleyenKullaniciID);
            e.HasOne(x => x.InceleyenKullanici).WithMany().HasForeignKey(x => x.InceleyenKullaniciID);
        });

        b.Entity<StajDefteriGunu>(e =>
        {
            e.ToTable("StajDefteriGunleri");
            e.HasKey(x => x.GunID);
            e.Property(x => x.CalismaKonusu).HasMaxLength(200).IsRequired();
            e.Property(x => x.Icerik).IsRequired(); // nvarchar(max)
            e.Property(x => x.SorumluNotu).HasMaxLength(1000);
            e.Property(x => x.SayfaDosyaAdi).HasMaxLength(260);
            e.Property(x => x.SayfaDosyaYolu).HasMaxLength(500);
            e.HasOne(x => x.Basvuru).WithMany(x => x.DefterGunleri).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.Imza).WithMany().HasForeignKey(x => x.ImzaID);
            e.HasIndex(x => new { x.BasvuruID, x.Tarih }).IsUnique();
            e.HasIndex(x => new { x.BasvuruID, x.GunNo }).IsUnique();
        });

        b.Entity<DefterEki>(e =>
        {
            e.ToTable("DefterEkleri");
            e.HasKey(x => x.EkID);
            e.Property(x => x.DosyaAdi).HasMaxLength(260).IsRequired();
            e.Property(x => x.DosyaYolu).HasMaxLength(500).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(300);
            e.HasOne(x => x.Gun).WithMany(x => x.Ekler).HasForeignKey(x => x.GunID);
        });

        b.Entity<IsyeriDegerlendirmesi>(e =>
        {
            e.ToTable("IsyeriDegerlendirmeleri", t =>
            {
                foreach (var kolon in new[] { "IseIlgiVeIstek", "Sorumluluk", "MeslekiBilgi", "CalismaHizi", "IletisimVeUyum", "DevamDuzeni" })
                    t.HasCheckConstraint($"CK_IsyeriDeg_{kolon}", $"[{kolon}] BETWEEN 1 AND 5");
            });
            e.HasKey(x => x.DegerlendirmeID);
            e.Property(x => x.Gorus).HasMaxLength(2000);
            e.HasOne(x => x.Basvuru).WithOne(x => x.IsyeriDegerlendirmesi).HasForeignKey<IsyeriDegerlendirmesi>(x => x.BasvuruID);
            e.HasOne(x => x.Sorumlu).WithMany(x => x.Degerlendirmeler).HasForeignKey(x => x.SorumluID);
            e.HasOne(x => x.Imza).WithMany().HasForeignKey(x => x.ImzaID);
        });

        b.Entity<IsyeriAnketi>(e =>
        {
            e.ToTable("IsyeriAnketleri", t =>
            {
                foreach (var kolon in new[] { "Ilgi", "Ogrenme", "Ortam", "Tavsiye" })
                    t.HasCheckConstraint($"CK_Anket_{kolon}", $"[{kolon}] BETWEEN 1 AND 5");
            });
            e.HasKey(x => x.AnketID);
            e.Ignore(x => x.Ortalama);
            e.Property(x => x.Gorus).HasMaxLength(500);
            e.HasOne(x => x.Basvuru).WithOne(x => x.IsyeriAnketi).HasForeignKey<IsyeriAnketi>(x => x.BasvuruID);
        });

        b.Entity<ElektronikImza>(e =>
        {
            e.ToTable("ElektronikImzalar");
            e.HasKey(x => x.ImzaID);
            e.Property(x => x.KisaKod).HasColumnType("char(19)").IsRequired();
            e.HasIndex(x => x.KisaKod).IsUnique();
            e.Property(x => x.ImzaDegeri).HasColumnType("char(64)").IsRequired();
            e.Property(x => x.IcerikOzeti).HasColumnType("char(64)").IsRequired();
            e.Property(x => x.IpAdresi).HasMaxLength(45);
            e.Property(x => x.TarayiciBilgisi).HasMaxLength(300);
            e.HasIndex(x => new { x.BelgeTuru, x.KayitID });
            e.HasOne(x => x.Sorumlu).WithMany().HasForeignKey(x => x.SorumluID);
            e.HasOne(x => x.OnayKodu).WithMany().HasForeignKey(x => x.OnayKoduID).OnDelete(DeleteBehavior.NoAction);
        });

        b.Entity<OnayKodu>(e =>
        {
            e.ToTable("OnayKodlari");
            e.HasKey(x => x.OnayKoduID);
            e.Property(x => x.KodHash).HasMaxLength(500).IsRequired();
            e.Property(x => x.IpAdresi).HasMaxLength(45);
            e.HasIndex(x => new { x.KullaniciID, x.GonderimTarihi });
            e.HasOne(x => x.Kullanici).WithMany().HasForeignKey(x => x.KullaniciID);
        });

        b.Entity<KomisyonKarari>(e =>
        {
            e.ToTable("KomisyonKararlari");
            e.HasKey(x => x.KararID);
            e.Property(x => x.Gerekce).HasMaxLength(2000);
            e.HasOne(x => x.Basvuru).WithMany(x => x.Kararlar).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.Uye).WithMany(x => x.Kararlar).HasForeignKey(x => x.UyeID);
        });

        b.Entity<Itiraz>(e =>
        {
            e.ToTable("Itirazlar");
            e.HasKey(x => x.ItirazID);
            e.Property(x => x.Metin).HasMaxLength(4000).IsRequired();
            e.Property(x => x.SonucAciklama).HasMaxLength(2000);
            e.HasOne(x => x.Basvuru).WithMany(x => x.Itirazlar).HasForeignKey(x => x.BasvuruID);
            e.HasOne(x => x.SonuclandiranUye).WithMany().HasForeignKey(x => x.SonuclandiranUyeID);
        });

        b.Entity<Duyuru>(e =>
        {
            e.ToTable("Duyurular");
            e.HasKey(x => x.DuyuruID);
            e.Property(x => x.Baslik).HasMaxLength(200).IsRequired();
            e.Property(x => x.Icerik).IsRequired();
            e.HasOne(x => x.OlusturanKullanici).WithMany().HasForeignKey(x => x.OlusturanKullaniciID);
        });

        b.Entity<Bildirim>(e =>
        {
            e.ToTable("Bildirimler");
            e.HasKey(x => x.BildirimID);
            e.Property(x => x.Baslik).HasMaxLength(200).IsRequired();
            e.Property(x => x.Mesaj).HasMaxLength(1000).IsRequired();
            e.Property(x => x.Link).HasMaxLength(300);
            e.HasOne(x => x.Kullanici).WithMany(x => x.Bildirimler).HasForeignKey(x => x.KullaniciID);
            e.HasIndex(x => new { x.KullaniciID, x.OkunduMu });
        });

        b.Entity<Belge>(e =>
        {
            e.ToTable("Belgeler");
            e.HasKey(x => x.BelgeID);
            e.Property(x => x.Baslik).HasMaxLength(200).IsRequired();
            e.Property(x => x.DosyaAdi).HasMaxLength(260).IsRequired();
            e.Property(x => x.DosyaYolu).HasMaxLength(500).IsRequired();
            e.Property(x => x.IcerikTipi).HasMaxLength(150).IsRequired();
            e.HasIndex(x => new { x.Kategori, x.Sira });
        });

        b.Entity<StajIlani>(e =>
        {
            e.ToTable("StajIlanlari", t => t.HasCheckConstraint("CK_Ilan_Kontenjan", "[Kontenjan] BETWEEN 1 AND 100"));
            e.HasKey(x => x.IlanID);
            e.Property(x => x.Baslik).HasMaxLength(150).IsRequired();
            e.Property(x => x.Aciklama).HasMaxLength(4000).IsRequired();
            e.Property(x => x.Departman).HasMaxLength(100).IsRequired();
            e.Property(x => x.IletisimEposta).HasMaxLength(150);
            e.HasOne(x => x.Firma).WithMany(x => x.Ilanlar).HasForeignKey(x => x.FirmaID);
            e.HasOne(x => x.Sorumlu).WithMany().HasForeignKey(x => x.SorumluID);
            e.HasIndex(x => new { x.YayindaMi, x.SonBasvuruTarihi });
        });

        b.Entity<IlanBasvurusu>(e =>
        {
            e.ToTable("IlanBasvurulari");
            e.HasKey(x => x.IlanBasvuruID);
            e.Property(x => x.Not).HasMaxLength(1000);
            e.Property(x => x.CvDosyaAdi).HasMaxLength(200);
            e.Property(x => x.CvDosyaYolu).HasMaxLength(300);
            e.Property(x => x.CevapNotu).HasMaxLength(500);
            e.HasOne(x => x.Ilan).WithMany(x => x.Basvurular).HasForeignKey(x => x.IlanID);
            e.HasOne(x => x.Ogrenci).WithMany().HasForeignKey(x => x.OgrenciID);
            e.HasOne(x => x.CevaplayanSorumlu).WithMany().HasForeignKey(x => x.CevaplayanSorumluID);
            e.HasMany(x => x.StajBasvurulari).WithOne(x => x.IlanBasvurusu).HasForeignKey(x => x.IlanBasvuruID);
            // Öğrenci bir ilana bir kez başvurur (geri çektiyse aynı kayıt yeniden açılır)
            e.HasIndex(x => new { x.IlanID, x.OgrenciID }).IsUnique();
        });

        // Silme davranışı: kayıtlar silinmez, pasife alınır. Yalnızca bir başvurunun/defter gününün
        // alt kayıtları (evrak, defter, karar, itiraz, ek) onunla birlikte silinir.
        // Bu ayrıca SQL Server'ın "multiple cascade paths" hatasını önler.
        foreach (var fk in b.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            var ustTablo = fk.PrincipalEntityType.ClrType;
            fk.DeleteBehavior = ustTablo == typeof(StajBasvurusu) || ustTablo == typeof(StajDefteriGunu)
                ? DeleteBehavior.Cascade
                : DeleteBehavior.Restrict;
        }

        SabitVerileriEkle(b);
    }

    // Sözlük ve ayar verileri migration ile birlikte oluşur
    private static void SabitVerileriEkle(ModelBuilder b)
    {
        b.Entity<EvrakTipi>().HasData(
            new EvrakTipi { EvrakTipiID = 1, Sira = 1, Kod = "FORM1", Ad = "Form 1 - Staj Başvuru Formu", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "İş yerine başvuru için kullanılır (opsiyonel)." },
            new EvrakTipi { EvrakTipiID = 2, Sira = 2, Kod = "FORM2", Ad = "Form 2 - Staj Kabul Formu", ZorunluMu = true, YukleyenRol = Rol.Ogrenci, Aciklama = "Öğrenci ve iş yeri tarafından ıslak imzalı doldurulur. Asıl nüshalar staj komisyonuna teslim edilir." },
            new EvrakTipi { EvrakTipiID = 3, Sira = 3, Kod = "SPAS", Ad = "SPAS Müstehaklık Belgesi", ZorunluMu = true, YukleyenRol = Rol.Ogrenci, Aciklama = "e-Devlet üzerinden alınır, Form 2 ile birlikte yüklenir." },
            new EvrakTipi { EvrakTipiID = 4, Sira = 4, Kod = "FORM6", Ad = "Form 6 - Zorunlu Staj Belgesi", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "Staj yapılacak kurum istiyorsa KPTO biriminden alınır." },
            new EvrakTipi { EvrakTipiID = 5, Sira = 5, Kod = "TRANSKRIPT", Ad = "Transkript", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "Ders döneminde staj yapacak öğrenciler için zorunludur." },
            new EvrakTipi { EvrakTipiID = 6, Sira = 6, Kod = "SGK", Ad = "SGK İşe Giriş Bildirgesi", ZorunluMu = true, YukleyenRol = Rol.Ogrenci, Aciklama = "Staja başlanan ilk iş günü e-Devlet üzerinden alınır." },
            new EvrakTipi { EvrakTipiID = 7, Sira = 7, Kod = "FORM3", Ad = "Form 3 - Staj Devam Formu", ZorunluMu = false, YukleyenRol = Rol.IsyeriSorumlusu, Aciklama = "Sistemdeki günlük defter onayları devam formunun yerine geçer; ıslak imzalı nüsha da yüklenebilir." },
            new EvrakTipi { EvrakTipiID = 8, Sira = 8, Kod = "FORM4", Ad = "Form 4 - Staj Değerlendirme Formu", ZorunluMu = false, YukleyenRol = Rol.IsyeriSorumlusu, Aciklama = "GİZLİ. İş yeri sorumlusu sistem üzerinden doldurur; taranmış nüsha da yüklenebilir." },
            new EvrakTipi { EvrakTipiID = 9, Sira = 9, Kod = "RAPOR", Ad = "Staj Raporu (imzalı-kaşeli)", ZorunluMu = true, YukleyenRol = Rol.Ogrenci, Aciklama = "Her sayfası imzalı ve kaşeli raporun taranmış hali." },
            new EvrakTipi { EvrakTipiID = 10, Sira = 10, Kod = "FORM7", Ad = "Form 7 - Staj İptal Formu", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "Stajdan vazgeçen öğrenci en geç 1 hafta içinde yükler." },
            new EvrakTipi { EvrakTipiID = 11, Sira = 11, Kod = "DEKONT", Ad = "Staj Ücreti Dekontu", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "İş yerinin stajyere ödediği staj ücretinin banka dekontu. Her ödeme için ayrı yüklenir; KPTO tarafından kontrol edilir." },
            new EvrakTipi { EvrakTipiID = 12, Sira = 12, Kod = "IZIN", Ad = "Sağlık Raporu / İzin Belgesi", ZorunluMu = false, YukleyenRol = Rol.Ogrenci, Aciklama = "Staj sırasında alınan hastalık veya mazeret izninin belgesi. İzinli günler stajın sonuna eklenir." });

        b.Entity<SistemAyari>().HasData(
            new SistemAyari { Anahtar = "Staj1GunSayisi", Deger = "20", Aciklama = "Staj 1 için gereken iş günü (Bölüm Esasları 2-c)" },
            new SistemAyari { Anahtar = "Staj2GunSayisi", Deger = "20", Aciklama = "Staj 2 için gereken iş günü (Bölüm Esasları 2-c)" },
            new SistemAyari { Anahtar = "StajMaxGun", Deger = "30", Aciklama = "Bir stajın (Staj 1 / Staj 2) en fazla kaç iş günü olabileceği" },
            new SistemAyari { Anahtar = "MinTamamlananYariyil", Deger = "4", Aciklama = "Staj 1'e başlamak için tamamlanması gereken yarıyıl (Yönerge 5-c)" },
            new SistemAyari { Anahtar = "MinBasvuruOnceHafta", Deger = "4", Aciklama = "Başvurunun staj başlangıcından en az kaç hafta önce yapılacağı (Yönerge 7-h)" },
            new SistemAyari { Anahtar = "HaftalikMaxGun", Deger = "6", Aciklama = "Haftada en fazla çalışılabilecek gün (Yönerge 5-d)" },
            new SistemAyari { Anahtar = "DersDonemiMinHaftalikGun", Deger = "3", Aciklama = "Ders döneminde haftalık en az staj günü (Rehber 6-b)" },
            new SistemAyari { Anahtar = "IptalBildirimSuresiGun", Deger = "7", Aciklama = "Form 7 yükleme süresi (gün)" },
            new SistemAyari { Anahtar = "ItirazSuresiGun", Deger = "7", Aciklama = "Sonuç ilanından sonra itiraz süresi (Yönerge 10-k)" },
            new SistemAyari { Anahtar = "DefterMinKarakter", Deger = "50", Aciklama = "Staj defterindeki günlük özet için en az karakter (ayrıntılı anlatım yüklenen rapor sayfasındadır)" },
            new SistemAyari { Anahtar = "MaxDosyaBoyutuMB", Deger = "10", Aciklama = "Yüklenebilecek en büyük dosya boyutu" },
            new SistemAyari { Anahtar = "IzinVerilenUzantilar", Deger = ".pdf,.jpg,.jpeg,.png", Aciklama = "Yüklenebilecek dosya türleri" },
            new SistemAyari { Anahtar = "BolumKodu", Deger = "3301", Aciklama = "Bölüm kodu: öğrenci numarasında giriş yılından sonra gelen rakamlar (ör. 243301001; kayıtta kontrol edilir)" },
            new SistemAyari { Anahtar = "SgkHatirlatmaGun", Deger = "3", Aciklama = "Staj başlangıcına kaç gün kala SGK girişi yapılmamışsa KPTO'ya hatırlatma gider" },
            new SistemAyari { Anahtar = "SgkCikisSuresiGun", Deger = "10", Aciklama = "Stajın bitiminden sonra SGK işten ayrılış bildirgesi için süre (gün); fakülte uygulamasına göre güncelleyiniz" },
            new SistemAyari { Anahtar = "Staj2MinTamamlananYariyil", Deger = "6", Aciklama = "Staj 2 için tamamlanması gereken yarıyıl (Staj 1 en erken 2. sınıf, Staj 2 en erken 3. sınıf sonunda)" });

        // Yalnızca tarihi kesin olan resmi tatiller; dini bayramlar her yıl komisyon panelinden eklenir.
        var tatiller = new (DateOnly Tarih, string Aciklama)[]
        {
            (new(2026, 1, 1), "Yılbaşı"),
            (new(2026, 3, 20), "Ramazan Bayramı 1. Gün"),
            (new(2026, 3, 21), "Ramazan Bayramı 2. Gün"),
            (new(2026, 3, 22), "Ramazan Bayramı 3. Gün"),
            (new(2026, 4, 23), "Ulusal Egemenlik ve Çocuk Bayramı"),
            (new(2026, 5, 1), "Emek ve Dayanışma Günü"),
            (new(2026, 5, 19), "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
            (new(2026, 5, 27), "Kurban Bayramı 1. Gün"),
            (new(2026, 5, 28), "Kurban Bayramı 2. Gün"),
            (new(2026, 5, 29), "Kurban Bayramı 3. Gün"),
            (new(2026, 5, 30), "Kurban Bayramı 4. Gün"),
            (new(2026, 7, 15), "Demokrasi ve Milli Birlik Günü"),
            (new(2026, 8, 30), "Zafer Bayramı"),
            (new(2026, 10, 29), "Cumhuriyet Bayramı"),
            (new(2027, 1, 1), "Yılbaşı"),
            (new(2027, 4, 23), "Ulusal Egemenlik ve Çocuk Bayramı"),
            (new(2027, 5, 1), "Emek ve Dayanışma Günü"),
            (new(2027, 5, 19), "Atatürk'ü Anma, Gençlik ve Spor Bayramı"),
            (new(2027, 7, 15), "Demokrasi ve Milli Birlik Günü"),
            (new(2027, 8, 30), "Zafer Bayramı"),
            (new(2027, 10, 29), "Cumhuriyet Bayramı"),
        };
        b.Entity<ResmiTatil>().HasData(tatiller.Select((t, i) => new ResmiTatil { TatilID = i + 1, Tarih = t.Tarih, Aciklama = t.Aciklama }));
    }
}
