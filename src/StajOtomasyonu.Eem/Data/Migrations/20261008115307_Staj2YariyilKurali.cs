using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Staj2YariyilKurali : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "MinTamamlananYariyil",
                column: "Aciklama",
                value: "Staj 1'e başlamak için tamamlanması gereken yarıyıl (Yönerge 5-c)");

            migrationBuilder.InsertData(
                table: "SistemAyarlari",
                columns: new[] { "Anahtar", "Aciklama", "Deger" },
                values: new object[] { "Staj2MinTamamlananYariyil", "Staj 2 için tamamlanması gereken yarıyıl (Staj 1 en erken 2. sınıf, Staj 2 en erken 3. sınıf sonunda)", "6" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "Staj2MinTamamlananYariyil");

            migrationBuilder.UpdateData(
                table: "SistemAyarlari",
                keyColumn: "Anahtar",
                keyValue: "MinTamamlananYariyil",
                column: "Aciklama",
                value: "Staja başlamak için tamamlanması gereken yarıyıl (Yönerge 5-c)");
        }
    }
}
