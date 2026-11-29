using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class KayitDogrulamaVeFirmaHavuzu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "DogrulamaDenemeSayisi",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "DogrulamaKoduGonderimTarihi",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DogrulamaKoduHash",
                table: "Kullanicilar",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DogrulamaKoduSonGecerlilik",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EpostaDogrulandiMi",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: true); // mevcut (sekreterin açtığı) hesaplar doğrulanmış sayılır

            migrationBuilder.CreateTable(
                name: "StajIlanlari",
                columns: table => new
                {
                    IlanID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FirmaID = table.Column<int>(type: "int", nullable: false),
                    SorumluID = table.Column<int>(type: "int", nullable: false),
                    Baslik = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Departman = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FaaliyetAlani = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    StajAsamasi = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Kontenjan = table.Column<int>(type: "int", nullable: false),
                    BaslangicTarihi = table.Column<DateOnly>(type: "date", nullable: true),
                    SonBasvuruTarihi = table.Column<DateOnly>(type: "date", nullable: false),
                    IletisimEposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    YayindaMi = table.Column<bool>(type: "bit", nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StajIlanlari", x => x.IlanID);
                    table.CheckConstraint("CK_Ilan_Kontenjan", "[Kontenjan] BETWEEN 1 AND 100");
                    table.ForeignKey(
                        name: "FK_StajIlanlari_Firmalar_FirmaID",
                        column: x => x.FirmaID,
                        principalTable: "Firmalar",
                        principalColumn: "FirmaID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StajIlanlari_IsyeriSorumlulari_SorumluID",
                        column: x => x.SorumluID,
                        principalTable: "IsyeriSorumlulari",
                        principalColumn: "SorumluID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[] { "OgrenciNoOneki", "Bölüm öğrenci numaralarının başladığı rakamlar (kayıtta kontrol edilir)", "233301" });

            migrationBuilder.CreateIndex(
                name: "IX_StajIlanlari_FirmaID",
                table: "StajIlanlari",
                column: "FirmaID");

            migrationBuilder.CreateIndex(
                name: "IX_StajIlanlari_SorumluID",
                table: "StajIlanlari",
                column: "SorumluID");

            migrationBuilder.CreateIndex(
                name: "IX_StajIlanlari_YayindaMi_SonBasvuruTarihi",
                table: "StajIlanlari",
                columns: new[] { "YayindaMi", "SonBasvuruTarihi" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "StajIlanlari");

            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki");

            migrationBuilder.DropColumn(
                name: "DogrulamaDenemeSayisi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "DogrulamaKoduGonderimTarihi",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "DogrulamaKoduHash",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "DogrulamaKoduSonGecerlilik",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "EpostaDogrulandiMi",
                table: "Kullanicilar");
        }
    }
}
