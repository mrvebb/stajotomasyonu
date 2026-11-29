using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class Belgeler : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Belgeler",
                columns: table => new
                {
                    BelgeID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Baslik = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Kategori = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    DosyaAdi = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    DosyaYolu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IcerikTipi = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    DosyaBoyutu = table.Column<long>(type: "bigint", nullable: false),
                    Sira = table.Column<int>(type: "int", nullable: false),
                    YayindaMi = table.Column<bool>(type: "bit", nullable: false),
                    YuklenmeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Belgeler", x => x.BelgeID);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_Kategori_Sira",
                table: "Belgeler",
                columns: new[] { "Kategori", "Sira" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Belgeler");
        }
    }
}
