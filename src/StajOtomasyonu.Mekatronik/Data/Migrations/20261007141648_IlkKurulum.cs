using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AkademikDonemler",
                columns: table => new
                {
                    DonemID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AkademikYil = table.Column<string>(type: "nvarchar(9)", maxLength: 9, nullable: false),
                    DonemTipi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    BaslangicTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    BitisTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    BasvuruSonTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    RaporSonTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AkademikDonemler", x => x.DonemID);
                });

            migrationBuilder.CreateTable(
                name: "EvrakTipleri",
                columns: table => new
                {
                    EvrakTipiID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Kod = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ZorunluMu = table.Column<bool>(type: "bit", nullable: false),
                    YukleyenRol = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EvrakTipleri", x => x.EvrakTipiID);
                });

            migrationBuilder.CreateTable(
                name: "Firmalar",
                columns: table => new
                {
                    FirmaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirmaAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    FaaliyetAlani = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Sektor = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Adres = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Sehir = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Ulke = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    YurtDisiMi = table.Column<bool>(type: "bit", nullable: false),
                    UniversiteKurumuMu = table.Column<bool>(type: "bit", nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    OnayDurumu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OnayAciklamasi = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Firmalar", x => x.FirmaID);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    KullaniciID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Email = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SifreHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Rol = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Ad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Soyad = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SonGirisTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.KullaniciID);
                });

            migrationBuilder.CreateTable(
                name: "ResmiTatiller",
                columns: table => new
                {
                    TatilID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ResmiTatiller", x => x.TatilID);
                });

            migrationBuilder.CreateTable(
                name: "SistemAyarlari",
                columns: table => new
                {
                    Anahtar = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Deger = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SistemAyarlari", x => x.Anahtar);
                });

            migrationBuilder.CreateTable(
                name: "Bildirimler",
                columns: table => new
                {
                    BildirimID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Mesaj = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Link = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    OkunduMu = table.Column<bool>(type: "bit", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Bildirimler", x => x.BildirimID);
                    table.ForeignKey(
                        name: "FK_Bildirimler_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Duyurular",
                columns: table => new
                {
                    DuyuruID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    YayinTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    YayindaMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturanKullaniciID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Duyurular", x => x.DuyuruID);
                    table.ForeignKey(
                        name: "FK_Duyurular_Kullanicilar_OlusturanKullaniciID",
                        column: x => x.OlusturanKullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IsyeriSorumlulari",
                columns: table => new
                {
                    SorumluID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    FirmaID = table.Column<int>(type: "int", nullable: false),
                    Unvan = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MezuniyetBolumu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsyeriSorumlulari", x => x.SorumluID);
                    table.ForeignKey(
                        name: "FK_IsyeriSorumlulari_Firmalar_FirmaID",
                        column: x => x.FirmaID,
                        principalTable: "Firmalar",
                        principalColumn: "FirmaID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsyeriSorumlulari_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "KomisyonUyeleri",
                columns: table => new
                {
                    UyeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    Unvan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Gorev = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KomisyonUyeleri", x => x.UyeID);
                    table.ForeignKey(
                        name: "FK_KomisyonUyeleri_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Ogrenciler",
                columns: table => new
                {
                    OgrenciID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    OgrenciNo = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    TCKN = table.Column<string>(type: "char(11)", nullable: false),
                    Sinif = table.Column<byte>(type: "tinyint", nullable: false),
                    TamamlananYariyil = table.Column<byte>(type: "tinyint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ogrenciler", x => x.OgrenciID);
                    table.CheckConstraint("CK_Ogrenci_Sinif", "[Sinif] BETWEEN 1 AND 6");
                    table.CheckConstraint("CK_Ogrenci_TCKN", "LEN([TCKN]) = 11");
                    table.ForeignKey(
                        name: "FK_Ogrenciler_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StajBasvurulari",
                columns: table => new
                {
                    BasvuruID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OgrenciID = table.Column<int>(type: "int", nullable: false),
                    FirmaID = table.Column<int>(type: "int", nullable: false),
                    SorumluID = table.Column<int>(type: "int", nullable: true),
                    DonemID = table.Column<int>(type: "int", nullable: false),
                    StajAsamasi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    StajTuru = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    StajDonemiTipi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Departman = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    BaslangicTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    BitisTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    CumartesiDahilMi = table.Column<bool>(type: "bit", nullable: false),
                    ToplamIsGunu = table.Column<int>(type: "int", nullable: false),
                    KabulEdilenGunSayisi = table.Column<int>(type: "int", nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GonderimTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SonucIlanTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IptalNedeni = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StajBasvurulari", x => x.BasvuruID);
                    table.CheckConstraint("CK_Basvuru_KabulGun", "[KabulEdilenGunSayisi] IS NULL OR [KabulEdilenGunSayisi] BETWEEN 0 AND [ToplamIsGunu]");
                    table.CheckConstraint("CK_Basvuru_Tarih", "[BitisTarihi] >= [BaslangicTarihi]");
                    table.ForeignKey(
                        name: "FK_StajBasvurulari_AkademikDonemler_DonemID",
                        column: x => x.DonemID,
                        principalTable: "AkademikDonemler",
                        principalColumn: "DonemID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajBasvurulari_Firmalar_FirmaID",
                        column: x => x.FirmaID,
                        principalTable: "Firmalar",
                        principalColumn: "FirmaID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajBasvurulari_IsyeriSorumlulari_SorumluID",
                        column: x => x.SorumluID,
                        principalTable: "IsyeriSorumlulari",
                        principalColumn: "SorumluID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajBasvurulari_Ogrenciler_OgrenciID",
                        column: x => x.OgrenciID,
                        principalTable: "Ogrenciler",
                        principalColumn: "OgrenciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IsyeriDegerlendirmeleri",
                columns: table => new
                {
                    DegerlendirmeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    SorumluID = table.Column<int>(type: "int", nullable: false),
                    IseIlgiVeIstek = table.Column<byte>(type: "tinyint", nullable: false),
                    Sorumluluk = table.Column<byte>(type: "tinyint", nullable: false),
                    MeslekiBilgi = table.Column<byte>(type: "tinyint", nullable: false),
                    CalismaHizi = table.Column<byte>(type: "tinyint", nullable: false),
                    IletisimVeUyum = table.Column<byte>(type: "tinyint", nullable: false),
                    DevamDuzeni = table.Column<byte>(type: "tinyint", nullable: false),
                    DevamYeterliMi = table.Column<bool>(type: "bit", nullable: false),
                    GenelSonuc = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Gorus = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DegerlendirmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsyeriDegerlendirmeleri", x => x.DegerlendirmeID);
                    table.CheckConstraint("CK_IsyeriDeg_CalismaHizi", "[CalismaHizi] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_IsyeriDeg_DevamDuzeni", "[DevamDuzeni] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_IsyeriDeg_IletisimVeUyum", "[IletisimVeUyum] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_IsyeriDeg_IseIlgiVeIstek", "[IseIlgiVeIstek] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_IsyeriDeg_MeslekiBilgi", "[MeslekiBilgi] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_IsyeriDeg_Sorumluluk", "[Sorumluluk] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_IsyeriDegerlendirmeleri_IsyeriSorumlulari_SorumluID",
                        column: x => x.SorumluID,
                        principalTable: "IsyeriSorumlulari",
                        principalColumn: "SorumluID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IsyeriDegerlendirmeleri_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Itirazlar",
                columns: table => new
                {
                    ItirazID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    Metin = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ItirazTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Durum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SonucAciklama = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    SonuclandiranUyeID = table.Column<int>(type: "int", nullable: true),
                    SonucTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Itirazlar", x => x.ItirazID);
                    table.ForeignKey(
                        name: "FK_Itirazlar_KomisyonUyeleri_SonuclandiranUyeID",
                        column: x => x.SonuclandiranUyeID,
                        principalTable: "KomisyonUyeleri",
                        principalColumn: "UyeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Itirazlar_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "KomisyonKararlari",
                columns: table => new
                {
                    KararID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    UyeID = table.Column<int>(type: "int", nullable: false),
                    KararAsamasi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Sonuc = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    KabulEdilenGun = table.Column<int>(type: "int", nullable: true),
                    Gerekce = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    MulakatTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DuzeltmeSonTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    KararTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KomisyonKararlari", x => x.KararID);
                    table.ForeignKey(
                        name: "FK_KomisyonKararlari_KomisyonUyeleri_UyeID",
                        column: x => x.UyeID,
                        principalTable: "KomisyonUyeleri",
                        principalColumn: "UyeID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KomisyonKararlari_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StajDefteriGunleri",
                columns: table => new
                {
                    GunID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    GunNo = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateOnly>(type: "date", nullable: false),
                    CalismaKonusu = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Icerik = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DevamDurumu = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SorumluOnayi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SorumluNotu = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OnayTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GuncellemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StajDefteriGunleri", x => x.GunID);
                    table.ForeignKey(
                        name: "FK_StajDefteriGunleri_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StajEvraklari",
                columns: table => new
                {
                    EvrakID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    EvrakTipiID = table.Column<int>(type: "int", nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DosyaBoyutu = table.Column<long>(type: "bigint", nullable: false),
                    IcerikTipi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    YukleyenKullaniciID = table.Column<int>(type: "int", nullable: false),
                    YuklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Durum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    RedNedeni = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    InceleyenKullaniciID = table.Column<int>(type: "int", nullable: true),
                    IncelemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StajEvraklari", x => x.EvrakID);
                    table.ForeignKey(
                        name: "FK_StajEvraklari_EvrakTipleri_EvrakTipiID",
                        column: x => x.EvrakTipiID,
                        principalTable: "EvrakTipleri",
                        principalColumn: "EvrakTipiID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajEvraklari_Kullanicilar_InceleyenKullaniciID",
                        column: x => x.InceleyenKullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajEvraklari_Kullanicilar_YukleyenKullaniciID",
                        column: x => x.YukleyenKullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajEvraklari_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "DefterEkleri",
                columns: table => new
                {
                    EkID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GunID = table.Column<int>(type: "int", nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    YuklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DefterEkleri", x => x.EkID);
                    table.ForeignKey(
                        name: "FK_DefterEkleri_StajDefteriGunleri_GunID",
                        column: x => x.GunID,
                        principalTable: "StajDefteriGunleri",
                        principalColumn: "GunID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "EvrakTipleri",
                columns: new[] { "EvrakTipiID", "Aciklama", "Ad", "Kod", "Sira", "YukleyenRol", "ZorunluMu" },
                values: new object[,]
                {
                    { 1, "İşyerine başvuru için kullanılır (opsiyonel).", "Form 1 - Staj Başvuru Formu", "FORM1", 1, "Ogrenci", false },
                    { 2, "Öğrenci ve işyeri tarafından ıslak imzalı doldurulur. Asıl nüshalar bölüm sekreterliğine teslim edilir.", "Form 2 - Staj Kabul Formu", "FORM2", 2, "Ogrenci", true },
                    { 3, "e-Devlet üzerinden alınır, Form 2 ile birlikte yüklenir.", "SPAS Müstehaklık Belgesi", "SPAS", 3, "Ogrenci", true },
                    { 4, "Staj yapılacak kurum istiyorsa KPTO biriminden alınır.", "Form 6 - Zorunlu Staj Belgesi", "FORM6", 4, "Ogrenci", false },
                    { 5, "Ders döneminde staj yapacak öğrenciler için zorunludur.", "Transkript", "TRANSKRIPT", 5, "Ogrenci", false },
                    { 6, "Staja başlanan ilk iş günü e-Devlet üzerinden alınır.", "SGK İşe Giriş Bildirgesi", "SGK", 6, "Ogrenci", true },
                    { 7, "Sistemdeki günlük defter onayları devam formunun yerine geçer; ıslak imzalı nüsha da yüklenebilir.", "Form 3 - Staj Devam Formu", "FORM3", 7, "IsyeriSorumlusu", false },
                    { 8, "GİZLİ. İşyeri sorumlusu sistem üzerinden doldurur; taranmış nüsha da yüklenebilir.", "Form 4 - Staj Değerlendirme Formu", "FORM4", 8, "IsyeriSorumlusu", false },
                    { 9, "Her sayfası imzalı ve kaşeli raporun taranmış hali.", "Staj Raporu (imzalı-kaşeli)", "RAPOR", 9, "Ogrenci", true },
                    { 10, "Stajdan vazgeçen öğrenci en geç 1 hafta içinde yükler.", "Form 7 - Staj İptal Formu", "FORM7", 10, "Ogrenci", false }
                });

            migrationBuilder.InsertData(
                table: "ResmiTatiller",
                columns: new[] { "TatilID", "Aciklama", "Tarih" },
                values: new object[,]
                {
                    { 1, "Yılbaşı", new DateOnly(2026, 1, 1) },
                    { 2, "Ramazan Bayramı 1. Gün", new DateOnly(2026, 3, 20) },
                    { 3, "Ramazan Bayramı 2. Gün", new DateOnly(2026, 3, 21) },
                    { 4, "Ramazan Bayramı 3. Gün", new DateOnly(2026, 3, 22) },
                    { 5, "Ulusal Egemenlik ve Çocuk Bayramı", new DateOnly(2026, 4, 23) },
                    { 6, "Emek ve Dayanışma Günü", new DateOnly(2026, 5, 1) },
                    { 7, "Atatürk'ü Anma, Gençlik ve Spor Bayramı", new DateOnly(2026, 5, 19) },
                    { 8, "Kurban Bayramı 1. Gün", new DateOnly(2026, 5, 27) },
                    { 9, "Kurban Bayramı 2. Gün", new DateOnly(2026, 5, 28) },
                    { 10, "Kurban Bayramı 3. Gün", new DateOnly(2026, 5, 29) },
                    { 11, "Kurban Bayramı 4. Gün", new DateOnly(2026, 5, 30) },
                    { 12, "Demokrasi ve Milli Birlik Günü", new DateOnly(2026, 7, 15) },
                    { 13, "Zafer Bayramı", new DateOnly(2026, 8, 30) },
                    { 14, "Cumhuriyet Bayramı", new DateOnly(2026, 10, 29) },
                    { 15, "Yılbaşı", new DateOnly(2027, 1, 1) },
                    { 16, "Ulusal Egemenlik ve Çocuk Bayramı", new DateOnly(2027, 4, 23) },
                    { 17, "Emek ve Dayanışma Günü", new DateOnly(2027, 5, 1) },
                    { 18, "Atatürk'ü Anma, Gençlik ve Spor Bayramı", new DateOnly(2027, 5, 19) },
                    { 19, "Demokrasi ve Milli Birlik Günü", new DateOnly(2027, 7, 15) },
                    { 20, "Zafer Bayramı", new DateOnly(2027, 8, 30) },
                    { 21, "Cumhuriyet Bayramı", new DateOnly(2027, 10, 29) }
                });

            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[,]
                {
                    { "DersDonemiMinHaftalikGun", "Ders döneminde haftalık en az staj günü (Rehber 6-b)", "3" },
                    { "HaftalikMaxGun", "Haftada en fazla çalışılabilecek gün (Yönerge 5-d)", "6" },
                    { "IptalBildirimSuresiGun", "Form 7 yükleme süresi (gün)", "7" },
                    { "ItirazSuresiGun", "Sonuç ilanından sonra itiraz süresi (Yönerge 10-k)", "7" },
                    { "IzinVerilenUzantilar", "Yüklenebilecek dosya türleri", ".pdf,.jpg,.jpeg,.png" },
                    { "MaxDosyaBoyutuMB", "Yüklenebilecek en büyük dosya boyutu", "10" },
                    { "MinBasvuruOnceHafta", "Başvurunun staj başlangıcından en az kaç hafta önce yapılacağı (Yönerge 7-h)", "4" },
                    { "MinTamamlananYariyil", "Staja başlamak için tamamlanması gereken yarıyıl (Yönerge 5-c)", "4" },
                    { "Staj1GunSayisi", "Staj 1 için gereken iş günü (Bölüm Esasları 2-c)", "20" },
                    { "Staj2GunSayisi", "Staj 2 için gereken iş günü (Bölüm Esasları 2-c)", "20" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_AkademikDonemler_AkademikYil_DonemTipi",
                table: "AkademikDonemler",
                columns: new[] { "AkademikYil", "DonemTipi" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bildirimler_KullaniciID_OkunduMu",
                table: "Bildirimler",
                columns: new[] { "KullaniciID", "OkunduMu" });

            migrationBuilder.CreateIndex(
                name: "IX_DefterEkleri_GunID",
                table: "DefterEkleri",
                column: "GunID");

            migrationBuilder.CreateIndex(
                name: "IX_Duyurular_OlusturanKullaniciID",
                table: "Duyurular",
                column: "OlusturanKullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_EvrakTipleri_Kod",
                table: "EvrakTipleri",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriDegerlendirmeleri_BasvuruID",
                table: "IsyeriDegerlendirmeleri",
                column: "BasvuruID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriDegerlendirmeleri_SorumluID",
                table: "IsyeriDegerlendirmeleri",
                column: "SorumluID");

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriSorumlulari_FirmaID",
                table: "IsyeriSorumlulari",
                column: "FirmaID");

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriSorumlulari_KullaniciID",
                table: "IsyeriSorumlulari",
                column: "KullaniciID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Itirazlar_BasvuruID",
                table: "Itirazlar",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_Itirazlar_SonuclandiranUyeID",
                table: "Itirazlar",
                column: "SonuclandiranUyeID");

            migrationBuilder.CreateIndex(
                name: "IX_KomisyonKararlari_BasvuruID",
                table: "KomisyonKararlari",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_KomisyonKararlari_UyeID",
                table: "KomisyonKararlari",
                column: "UyeID");

            migrationBuilder.CreateIndex(
                name: "IX_KomisyonUyeleri_KullaniciID",
                table: "KomisyonUyeleri",
                column: "KullaniciID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_Email",
                table: "Kullanicilar",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_KullaniciID",
                table: "Ogrenciler",
                column: "KullaniciID",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_OgrenciNo",
                table: "Ogrenciler",
                column: "OgrenciNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ogrenciler_TCKN",
                table: "Ogrenciler",
                column: "TCKN",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ResmiTatiller_Tarih",
                table: "ResmiTatiller",
                column: "Tarih",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_DonemID_Durum",
                table: "StajBasvurulari",
                columns: new[] { "DonemID", "Durum" });

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_FirmaID",
                table: "StajBasvurulari",
                column: "FirmaID");

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_SorumluID",
                table: "StajBasvurulari",
                column: "SorumluID");

            migrationBuilder.CreateIndex(
                name: "UX_Basvuru_AktifAsama",
                table: "StajBasvurulari",
                columns: new[] { "OgrenciID", "StajAsamasi" },
                unique: true,
                filter: "[Durum] <> 'Reddedildi' AND [Durum] <> 'IptalEdildi' AND [Durum] <> 'Basarisiz'");

            migrationBuilder.CreateIndex(
                name: "IX_StajDefteriGunleri_BasvuruID_GunNo",
                table: "StajDefteriGunleri",
                columns: new[] { "BasvuruID", "GunNo" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StajDefteriGunleri_BasvuruID_Tarih",
                table: "StajDefteriGunleri",
                columns: new[] { "BasvuruID", "Tarih" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StajEvraklari_BasvuruID",
                table: "StajEvraklari",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_StajEvraklari_EvrakTipiID",
                table: "StajEvraklari",
                column: "EvrakTipiID");

            migrationBuilder.CreateIndex(
                name: "IX_StajEvraklari_InceleyenKullaniciID",
                table: "StajEvraklari",
                column: "InceleyenKullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_StajEvraklari_YukleyenKullaniciID",
                table: "StajEvraklari",
                column: "YukleyenKullaniciID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Bildirimler");

            migrationBuilder.DropTable(
                name: "DefterEkleri");

            migrationBuilder.DropTable(
                name: "Duyurular");

            migrationBuilder.DropTable(
                name: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropTable(
                name: "Itirazlar");

            migrationBuilder.DropTable(
                name: "KomisyonKararlari");

            migrationBuilder.DropTable(
                name: "ResmiTatiller");

            migrationBuilder.DropTable(
                name: "SistemAyarlari");

            migrationBuilder.DropTable(
                name: "StajEvraklari");

            migrationBuilder.DropTable(
                name: "StajDefteriGunleri");

            migrationBuilder.DropTable(
                name: "KomisyonUyeleri");

            migrationBuilder.DropTable(
                name: "EvrakTipleri");

            migrationBuilder.DropTable(
                name: "StajBasvurulari");

            migrationBuilder.DropTable(
                name: "AkademikDonemler");

            migrationBuilder.DropTable(
                name: "IsyeriSorumlulari");

            migrationBuilder.DropTable(
                name: "Ogrenciler");

            migrationBuilder.DropTable(
                name: "Firmalar");

            migrationBuilder.DropTable(
                name: "Kullanicilar");
        }
    }
}
