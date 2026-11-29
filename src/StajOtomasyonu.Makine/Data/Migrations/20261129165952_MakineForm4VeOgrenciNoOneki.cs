using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class MakineForm4VeOgrenciNoOneki : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "GelisimOnerisi",
                table: "IsyeriDegerlendirmeleri",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<byte>(
                name: "KisilerArasiUyum",
                table: "IsyeriDegerlendirmeleri",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233303");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IsyeriDeg_KisilerArasiUyum",
                table: "IsyeriDegerlendirmeleri",
                sql: "[KisilerArasiUyum] BETWEEN 1 AND 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IsyeriDeg_KisilerArasiUyum",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropColumn(
                name: "GelisimOnerisi",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropColumn(
                name: "KisilerArasiUyum",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233302");
        }
    }
}
