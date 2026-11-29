using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlanStajTuru : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "StajAsamasi",
                table: "StajIlanlari",
                newName: "StajTuru");

            // Eski değerler Staj 1/Staj 2 anlamındaydı; yeni sütunda Zorunlu/Gönüllü olarak okunmasın diye
            // mevcut ilanlar "zorunlu veya gönüllü" (NULL) yapılır
            migrationBuilder.Sql("UPDATE StajIlanlari SET StajTuru = NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE StajIlanlari SET StajTuru = NULL");

            migrationBuilder.RenameColumn(
                name: "StajTuru",
                table: "StajIlanlari",
                newName: "StajAsamasi");
        }
    }
}
