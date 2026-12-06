using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StajMaxGun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[] { "StajMaxGun", "Bir stajın (Staj 1 / Staj 2) en fazla kaç iş günü olabileceği", "30" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "StajMaxGun");
        }
    }
}
