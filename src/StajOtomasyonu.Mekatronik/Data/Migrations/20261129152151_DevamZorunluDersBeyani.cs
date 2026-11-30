using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class DevamZorunluDersBeyani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "DevamZorunluDersYok",
                table: "StajBasvurulari",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Bu kuraldan önce açılmış ders dönemi stajları beyanlı sayılır (yeni kural onları geriye dönük engellemesin)
            migrationBuilder.Sql("UPDATE StajBasvurulari SET DevamZorunluDersYok = 1 WHERE StajDonemiTipi = N'DersDonemi'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DevamZorunluDersYok",
                table: "StajBasvurulari");
        }
    }
}
