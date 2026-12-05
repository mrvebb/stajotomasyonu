using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IslemGecmisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IslemKayitlari",
                columns: table => new
                {
                    IslemKaydiID = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false),
                    KullaniciID = table.Column<int>(type: "int", nullable: true),
                    AdSoyad = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Eposta = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Rol = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    IpAdresi = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    Islem = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Hedef = table.Column<string>(type: "nvarchar(250)", maxLength: 250, nullable: true),
                    BasvuruID = table.Column<int>(type: "int", nullable: true),
                    Basarili = table.Column<bool>(type: "bit", nullable: false),
                    Kaynak = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IslemKayitlari", x => x.IslemKaydiID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IslemKayitlari_BasvuruID",
                table: "IslemKayitlari",
                column: "BasvuruID");

            migrationBuilder.CreateIndex(
                name: "IX_IslemKayitlari_KullaniciID",
                table: "IslemKayitlari",
                column: "KullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_IslemKayitlari_Tarih",
                table: "IslemKayitlari",
                column: "Tarih");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IslemKayitlari");
        }
    }
}
