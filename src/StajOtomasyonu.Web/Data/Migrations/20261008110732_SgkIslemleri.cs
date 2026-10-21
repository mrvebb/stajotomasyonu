using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SgkIslemleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "IptalTarihi",
                table: "StajBasvurulari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SgkBelgeNo",
                table: "StajBasvurulari",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SgkCikisKayitTarihi",
                table: "StajBasvurulari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SgkCikisTarihi",
                table: "StajBasvurulari",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SgkCikisYapanKullaniciID",
                table: "StajBasvurulari",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SgkGirisKayitTarihi",
                table: "StajBasvurulari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "SgkGirisTarihi",
                table: "StajBasvurulari",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SgkGirisYapanKullaniciID",
                table: "StajBasvurulari",
                type: "int",
                nullable: true);

            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[,]
                {
                    { "SgkCikisSuresiGun", "Stajın bitiminden sonra SGK işten ayrılış bildirgesi için süre (gün); fakülte uygulamasına göre güncelleyiniz", "10" },
                    { "SgkHatirlatmaGun", "Staj başlangıcına kaç gün kala SGK girişi yapılmamışsa SGK sorumlusuna hatırlatma gider", "3" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_SgkCikisYapanKullaniciID",
                table: "StajBasvurulari",
                column: "SgkCikisYapanKullaniciID");

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_SgkGirisYapanKullaniciID",
                table: "StajBasvurulari",
                column: "SgkGirisYapanKullaniciID");

            migrationBuilder.AddForeignKey(
                name: "FK_StajBasvurulari_Kullanicilar_SgkCikisYapanKullaniciID",
                table: "StajBasvurulari",
                column: "SgkCikisYapanKullaniciID",
                principalTable: "Kullanicilar",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StajBasvurulari_Kullanicilar_SgkGirisYapanKullaniciID",
                table: "StajBasvurulari",
                column: "SgkGirisYapanKullaniciID",
                principalTable: "Kullanicilar",
                principalColumn: "KullaniciID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StajBasvurulari_Kullanicilar_SgkCikisYapanKullaniciID",
                table: "StajBasvurulari");

            migrationBuilder.DropForeignKey(
                name: "FK_StajBasvurulari_Kullanicilar_SgkGirisYapanKullaniciID",
                table: "StajBasvurulari");

            migrationBuilder.DropIndex(
                name: "IX_StajBasvurulari_SgkCikisYapanKullaniciID",
                table: "StajBasvurulari");

            migrationBuilder.DropIndex(
                name: "IX_StajBasvurulari_SgkGirisYapanKullaniciID",
                table: "StajBasvurulari");

            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "SgkCikisSuresiGun");

            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "SgkHatirlatmaGun");

            migrationBuilder.DropColumn(
                name: "IptalTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkBelgeNo",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkCikisKayitTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkCikisTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkCikisYapanKullaniciID",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkGirisKayitTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkGirisTarihi",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkGirisYapanKullaniciID",
                table: "StajBasvurulari");
        }
    }
}
