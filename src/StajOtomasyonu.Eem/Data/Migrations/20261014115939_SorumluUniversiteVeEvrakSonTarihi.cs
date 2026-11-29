using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class SorumluUniversiteVeEvrakSonTarihi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MezunUniversite",
                table: "IsyeriSorumlulari",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "MezuniyetYili",
                table: "IsyeriSorumlulari",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EvrakSonTarihi",
                table: "AkademikDonemler",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // Mevcut dönemler için son evrak tarihi başvuru son tarihinden 1 hafta sonraya (staj bitişini aşmadan) ayarlanır
            migrationBuilder.Sql(@"UPDATE [AkademikDonemler]
SET [EvrakSonTarihi] = CASE WHEN DATEADD(day, 7, [BasvuruSonTarihi]) > [BitisTarihi] THEN [BitisTarihi] ELSE DATEADD(day, 7, [BasvuruSonTarihi]) END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MezunUniversite",
                table: "IsyeriSorumlulari");

            migrationBuilder.DropColumn(
                name: "MezuniyetYili",
                table: "IsyeriSorumlulari");

            migrationBuilder.DropColumn(
                name: "EvrakSonTarihi",
                table: "AkademikDonemler");
        }
    }
}
