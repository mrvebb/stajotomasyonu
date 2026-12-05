using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class KurumTuru : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Önce yeni sütun eklenir (varsayılan Özel), "Üniversite kurumu" işaretli kurumlar Üniversite olur, sonra eski sütun kaldırılır
            migrationBuilder.AddColumn<string>(
                name: "KurumTuru",
                table: "Firmalar",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: false,
                defaultValue: "Ozel");

            migrationBuilder.Sql("UPDATE Firmalar SET KurumTuru = N'Universite' WHERE UniversiteKurumuMu = 1");

            migrationBuilder.DropColumn(
                name: "UniversiteKurumuMu",
                table: "Firmalar");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UniversiteKurumuMu",
                table: "Firmalar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("UPDATE Firmalar SET UniversiteKurumuMu = 1 WHERE KurumTuru = N'Universite'");

            migrationBuilder.DropColumn(
                name: "KurumTuru",
                table: "Firmalar");
        }
    }
}
