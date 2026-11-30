using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SorumluOnayKodu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "OnayKoduID",
                table: "ElektronikImzalar",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "OnayKodlari",
                columns: table => new
                {
                    OnayKoduID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    KodHash = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    GonderimTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SonGecerlilik = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DenemeSayisi = table.Column<int>(type: "int", nullable: false),
                    KullanimTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OnayKodlari", x => x.OnayKoduID);
                    table.ForeignKey(
                        name: "FK_OnayKodlari_Kullanicilar_KullaniciID",
                        column: x => x.KullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ElektronikImzalar_OnayKoduID",
                table: "ElektronikImzalar",
                column: "OnayKoduID");

            migrationBuilder.CreateIndex(
                name: "IX_OnayKodlari_KullaniciID_GonderimTarihi",
                table: "OnayKodlari",
                columns: new[] { "KullaniciID", "GonderimTarihi" });

            migrationBuilder.AddForeignKey(
                name: "FK_ElektronikImzalar_OnayKodlari_OnayKoduID",
                table: "ElektronikImzalar",
                column: "OnayKoduID",
                principalTable: "OnayKodlari",
                principalColumn: "OnayKoduID",
                onDelete: ReferentialAction.Restrict);

            // Ortak e-imza şifresi kaldırıldı: eski demo veritabanlarındaki duyuru metni güncellenir
            migrationBuilder.Sql(
                "UPDATE Duyurular SET Icerik = REPLACE(Icerik, N'her günü şifresiyle e-imzalayarak', N'her günü e-postasına gelen doğrulama koduyla e-imzalayarak') " +
                "WHERE Icerik LIKE N'%her günü şifresiyle e-imzalayarak%'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ElektronikImzalar_OnayKodlari_OnayKoduID",
                table: "ElektronikImzalar");

            migrationBuilder.DropTable(
                name: "OnayKodlari");

            migrationBuilder.DropIndex(
                name: "IX_ElektronikImzalar_OnayKoduID",
                table: "ElektronikImzalar");

            migrationBuilder.DropColumn(
                name: "OnayKoduID",
                table: "ElektronikImzalar");
        }
    }
}
