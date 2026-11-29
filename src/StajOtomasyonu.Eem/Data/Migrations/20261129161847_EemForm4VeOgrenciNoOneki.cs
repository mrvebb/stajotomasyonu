using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class EemForm4VeOgrenciNoOneki : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte>(
                name: "KurumKurallarinaUyum",
                table: "IsyeriDegerlendirmeleri",
                type: "tinyint",
                nullable: false,
                defaultValue: (byte)0);

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233302");

            migrationBuilder.AddCheckConstraint(
                name: "CK_IsyeriDeg_KurumKurallarinaUyum",
                table: "IsyeriDegerlendirmeleri",
                sql: "[KurumKurallarinaUyum] BETWEEN 1 AND 5");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_IsyeriDeg_KurumKurallarinaUyum",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.DropColumn(
                name: "KurumKurallarinaUyum",
                table: "IsyeriDegerlendirmeleri");

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233301");
        }
    }
}
