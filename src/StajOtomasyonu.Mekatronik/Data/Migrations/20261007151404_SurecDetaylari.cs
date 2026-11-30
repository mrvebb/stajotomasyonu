using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SurecDetaylari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AsilTeslimAlindiMi",
                table: "StajEvraklari",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "AsilTeslimTarihi",
                table: "StajEvraklari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "MulakatTarihi",
                table: "StajBasvurulari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MulakatYeri",
                table: "StajBasvurulari",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "SifreDegistirmeliMi",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[] { "DefterMinKarakter", "Staj defterinde bir gün için yazılması gereken en az karakter", "200" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "DefterMinKarakter");

            migrationBuilder.DropColumn(
                name: "AsilTeslimAlindiMi",
                table: "StajEvraklari");

            migrationBuilder.DropColumn(
                name: "AsilTeslimTarihi",
                table: "StajEvraklari");

            migrationBuilder.DropColumn(
                name: "MulakatTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "MulakatYeri",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SifreDegistirmeliMi",
                table: "Kullanicilar");
        }
    }
}
