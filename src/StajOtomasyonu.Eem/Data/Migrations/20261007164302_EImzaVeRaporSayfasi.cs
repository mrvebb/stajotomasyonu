using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class EImzaVeRaporSayfasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ImzaID",
                table: "StajDefteriGunleri",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SayfaDosyaAdi",
                table: "StajDefteriGunleri",
                type: "nvarchar(260)",
                maxLength: 260,
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SayfaDosyaBoyutu",
                table: "StajDefteriGunleri",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SayfaDosyaYolu",
                table: "StajDefteriGunleri",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ImzaID",
                table: "IsyeriDegerlendirmeleri",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ElektronikImzalar",
                columns: table => new
                {
                    ImzaID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    KisaKod = table.Column<string>(type: "char(19)", nullable: false),
                    ImzaDegeri = table.Column<string>(type: "char(64)", nullable: false),
                    IcerikOzeti = table.Column<string>(type: "char(64)", nullable: false),
                    BelgeTuru = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    KayitID = table.Column<int>(type: "int", nullable: false),
                    SorumluID = table.Column<int>(type: "int", nullable: false),
                    KullaniciID = table.Column<int>(type: "int", nullable: false),
                    ImzaTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IpAdresi = table.Column<string>(type: "nvarchar(45)", maxLength: 45, nullable: true),
                    TarayiciBilgisi = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ElektronikImzalar", x => x.ImzaID);
                    table.ForeignKey(
                        name: "FK_ElektronikImzalar_IsyeriSorumlulari_SorumluID",
                        column: x => x.SorumluID,
                        principalTable: "IsyeriSorumlulari",
                        principalColumn: "SorumluID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "DefterMinKarakter",
                columns: new[] { "Aciklama", "Deger" },
                values: new object[] { "Staj defterindeki günlük özet için en az karakter (ayrıntılı anlatım yüklenen rapor sayfasındadır)", "50" });

            migrationBuilder.CreateIndex(
                name: "IX_StajDefteriGunleri_ImzaID",
                table: "StajDefteriGunleri",
                column: "ImzaID");

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriDegerlendirmeleri_ImzaID",
                table: "IsyeriDegerlendirmeleri",
                column: "ImzaID");

            migrationBuilder.CreateIndex(
                name: "IX_ElektronikImzalar_BelgeTuru_KayitID",
                table: "ElektronikImzalar",
                columns: new[] { "BelgeTuru", "KayitID" });

            migrationBuilder.CreateIndex(
                name: "IX_ElektronikImzalar_KisaKod",
                table: "ElektronikImzalar",
                column: "KisaKod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ElektronikImzalar_SorumluID",
                table: "ElektronikImzalar",
                column: "SorumluID");

            migrationBuilder.AddForeignKey(
                name: "FK_IsyeriDegerlendirmeleri_ElektronikImzalar_ImzaID",
                table: "IsyeriDegerlendirmeleri",
                column: "ImzaID",
                principalTable: "ElektronikImzalar",
                principalColumn: "ImzaID",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StajDefteriGunleri_ElektronikImzalar_ImzaID",
                table: "StajDefteriGunleri",
                column: "ImzaID",
                principalTable: "ElektronikImzalar",
                principalColumn: "ImzaID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_IsyeriDegerlendirmeleri_ElektronikImzalar_ImzaID",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropForeignKey(
                name: "FK_StajDefteriGunleri_ElektronikImzalar_ImzaID",
                table: "StajDefteriGunleri");

            migrationBuilder.DropTable(
                name: "ElektronikImzalar");

            migrationBuilder.DropIndex(
                name: "IX_StajDefteriGunleri_ImzaID",
                table: "StajDefteriGunleri");

            migrationBuilder.DropIndex(
                name: "IX_IsyeriDegerlendirmeleri_ImzaID",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropColumn(
                name: "ImzaID",
                table: "StajDefteriGunleri");

            migrationBuilder.DropColumn(
                name: "SayfaDosyaAdi",
                table: "StajDefteriGunleri");

            migrationBuilder.DropColumn(
                name: "SayfaDosyaBoyutu",
                table: "StajDefteriGunleri");

            migrationBuilder.DropColumn(
                name: "SayfaDosyaYolu",
                table: "StajDefteriGunleri");

            migrationBuilder.DropColumn(
                name: "ImzaID",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "DefterMinKarakter",
                columns: new[] { "Aciklama", "Deger" },
                values: new object[] { "Staj defterinde bir gün için yazılması gereken en az karakter", "200" });
        }
    }
}
