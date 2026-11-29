using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class KptoVeKomisyonYetkileri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Sigorta işlemleri KPTO'ya taşındı: SGK sorumlusu hesapları KPTO personeli olur, eski bildirim bağlantıları güncellenir
            migrationBuilder.Sql("UPDATE Kullanicilar SET Rol = 'Kpto' WHERE Rol = 'SgkSorumlusu';");
            migrationBuilder.Sql("UPDATE Bildirimler SET Link = REPLACE(Link, '/Sgk/Panel', '/Kpto/Panel') WHERE Link LIKE '/Sgk/Panel%';");

            // Bölüm sekreteri rolü kaldırıldı; yetkileri staj komisyonunda. Eski sekreter hesapları, yazdıkları duyuru vb.
            // kayıtlar bozulmasın diye silinmez: pasif komisyon üyesi olarak saklanır (gerekirse yönetimden aktifleştirilir).
            migrationBuilder.Sql("""
                INSERT INTO KomisyonUyeleri (KullaniciID, Unvan, Gorev)
                SELECT KullaniciID, N'Bölüm Sekreteri', 'Uye' FROM Kullanicilar
                WHERE Rol = 'Admin' AND KullaniciID NOT IN (SELECT KullaniciID FROM KomisyonUyeleri);
                UPDATE Kullanicilar SET Rol = 'Komisyon', AktifMi = 0 WHERE Rol = 'Admin';
                UPDATE Bildirimler SET Link = '/Komisyon/Panel' WHERE Link = '/Admin/Panel' OR Link = '/Admin';
                """);

            migrationBuilder.AddColumn<int>(
                name: "IzinGunSayisi",
                table: "StajBasvurulari",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "BasvuruDuzenlemeleri",
                columns: table => new
                {
                    DuzenlemeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Durum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Degisiklikler = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BasvuruDuzenlemeleri", x => x.DuzenlemeID);
                    table.ForeignKey(
                        name: "FK_BasvuruDuzenlemeleri_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BasvuruDuzenlemeleri_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "StajIzinleri",
                columns: table => new
                {
                    IzinID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    BaslangicTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    GunSayisi = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    EskiBitisTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    YeniBitisTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    KayitTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KaydedenKullaniciID = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StajIzinleri", x => x.IzinID);
                    table.CheckConstraint("CK_Izin_Gun", "[GunSayisi] BETWEEN 1 AND 60");
                    table.ForeignKey(
                        name: "FK_StajIzinleri_Kullanicilar_KaydedenKullaniciID",
                        column: x => x.KaydedenKullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajIzinleri_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 2,
                column: "Aciklama",
                value: "Öğrenci ve işyeri tarafından ıslak imzalı doldurulur. Asıl nüshalar staj komisyonuna teslim edilir.");

            migrationBuilder.InsertData(
                table: "EvrakTipleri",
                columns: new[] { "EvrakTipiID", "Aciklama", "Ad", "Kod", "Sira", "YukleyenRol", "ZorunluMu" },
                values: new object[,]
                {
                    { 11, "İşyerinin stajyere ödediği staj ücretinin banka dekontu. Her ödeme için ayrı yüklenir; KPTO tarafından kontrol edilir.", "Staj Ücreti Dekontu", "DEKONT", 11, "Ogrenci", false },
                    { 12, "Staj sırasında alınan hastalık veya mazeret izninin belgesi. İzinli günler stajın sonuna eklenir.", "Sağlık Raporu / İzin Belgesi", "IZIN", 12, "Ogrenci", false }
                });

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "SgkHatirlatmaGun",
                column: "Aciklama",
                value: "Staj başlangıcına kaç gün kala SGK girişi yapılmamışsa KPTO'ya hatırlatma gider");

            migrationBuilder.CreateIndex(
                name: "IX_BasvuruDuzenlemeleri_BasvuruID",
                table: "BasvuruDuzenlemeleri",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_BasvuruDuzenlemeleri_KullaniciID",
                table: "BasvuruDuzenlemeleri",
                column: "KullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_StajIzinleri_BasvuruID",
                table: "StajIzinleri",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_StajIzinleri_KaydedenKullaniciID",
                table: "StajIzinleri",
                column: "KaydedenKullaniciID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BasvuruDuzenlemeleri");

            migrationBuilder.DropTable(
                name: "StajIzinleri");

            migrationBuilder.DeleteData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 11);

            migrationBuilder.DeleteData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 12);

            migrationBuilder.DropColumn(
                name: "IzinGunSayisi",
                table: "StajBasvurulari");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 2,
                column: "Aciklama",
                value: "Öğrenci ve işyeri tarafından ıslak imzalı doldurulur. Asıl nüshalar bölüm sekreterliğine teslim edilir.");

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "SgkHatirlatmaGun",
                column: "Aciklama",
                value: "Staj başlangıcına kaç gün kala SGK girişi yapılmamışsa SGK sorumlusuna hatırlatma gider");

            migrationBuilder.Sql("UPDATE Kullanicilar SET Rol = 'SgkSorumlusu' WHERE Rol = 'Kpto';");
        }
    }
}
