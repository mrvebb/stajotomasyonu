using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class MekatronikOgrenciNoOnekleri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233304,233314");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "OgrenciNoOneki",
                column: "Deger",
                value: "233302");
        }
    }
}
