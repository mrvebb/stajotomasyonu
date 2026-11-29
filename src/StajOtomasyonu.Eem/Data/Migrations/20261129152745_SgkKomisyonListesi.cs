using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SgkKomisyonListesi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SgkListesiID",
                table: "StajBasvurulari",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "SgkListeleri",
                columns: table => new
                {
                    SgkListesiID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    GonderimTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    GonderenKullaniciID = table.Column<int>(type: "int", nullable: false),
                    KayitSayisi = table.Column<int>(type: "int", nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SgkListeleri", x => x.SgkListesiID);
                    table.ForeignKey(
                        name: "FK_SgkListeleri_Kullanicilar_GonderenKullaniciID",
                        column: x => x.GonderenKullaniciID,
                        principalTable: "Kullanicilar",
                        principalColumn: "KullaniciID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_SgkListesiID",
                table: "StajBasvurulari",
                column: "SgkListesiID");

            migrationBuilder.CreateIndex(
                name: "IX_SgkListeleri_GonderenKullaniciID",
                table: "SgkListeleri",
                column: "GonderenKullaniciID");

            migrationBuilder.AddForeignKey(
                name: "FK_StajBasvurulari_SgkListeleri_SgkListesiID",
                table: "StajBasvurulari",
                column: "SgkListesiID",
                principalTable: "SgkListeleri",
                principalColumn: "SgkListesiID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StajBasvurulari_SgkListeleri_SgkListesiID",
                table: "StajBasvurulari");

            migrationBuilder.DropTable(
                name: "SgkListeleri");

            migrationBuilder.DropIndex(
                name: "IX_StajBasvurulari_SgkListesiID",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkListesiID",
                table: "StajBasvurulari");
        }
    }
}
