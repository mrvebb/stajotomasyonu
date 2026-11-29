using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class StajBasvurusuIlanBaglantisi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "IlanBasvuruID",
                table: "StajBasvurulari",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_StajBasvurulari_IlanBasvuruID",
                table: "StajBasvurulari",
                column: "IlanBasvuruID");

            migrationBuilder.AddForeignKey(
                name: "FK_StajBasvurulari_IlanBasvurulari_IlanBasvuruID",
                table: "StajBasvurulari",
                column: "IlanBasvuruID",
                principalTable: "IlanBasvurulari",
                principalColumn: "IlanBasvuruID",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StajBasvurulari_IlanBasvurulari_IlanBasvuruID",
                table: "StajBasvurulari");

            migrationBuilder.DropIndex(
                name: "IX_StajBasvurulari_IlanBasvuruID",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "IlanBasvuruID",
                table: "StajBasvurulari");
        }
    }
}
