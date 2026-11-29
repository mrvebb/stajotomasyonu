using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IzinKomisyonOnayi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Durum",
                table: "StajIzinleri",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                // Bu sürümden önce eklenen izinler komisyon onayı olmadan uygulanmıştı: onaylı sayılır
                defaultValue: "Onaylandi");

            migrationBuilder.AddColumn<string>(
                name: "KararNotu",
                table: "StajIzinleri",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "KararTarihi",
                table: "StajIzinleri",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "KararVerenKullaniciID",
                table: "StajIzinleri",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StajIzinleri_Durum",
                table: "StajIzinleri",
                column: "Durum");

            migrationBuilder.CreateIndex(
                name: "IX_StajIzinleri_KararVerenKullaniciID",
                table: "StajIzinleri",
                column: "KararVerenKullaniciID");

            migrationBuilder.AddForeignKey(
                name: "FK_StajIzinleri_Kullanicilar_KararVerenKullaniciID",
                table: "StajIzinleri",
                column: "KararVerenKullaniciID",
                principalTable: "Kullanicilar",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StajIzinleri_Kullanicilar_KararVerenKullaniciID",
                table: "StajIzinleri");

            migrationBuilder.DropIndex(
                name: "IX_StajIzinleri_Durum",
                table: "StajIzinleri");

            migrationBuilder.DropIndex(
                name: "IX_StajIzinleri_KararVerenKullaniciID",
                table: "StajIzinleri");

            migrationBuilder.DropColumn(
                name: "Durum",
                table: "StajIzinleri");

            migrationBuilder.DropColumn(
                name: "KararNotu",
                table: "StajIzinleri");

            migrationBuilder.DropColumn(
                name: "KararTarihi",
                table: "StajIzinleri");

            migrationBuilder.DropColumn(
                name: "KararVerenKullaniciID",
                table: "StajIzinleri");
        }
    }
}
