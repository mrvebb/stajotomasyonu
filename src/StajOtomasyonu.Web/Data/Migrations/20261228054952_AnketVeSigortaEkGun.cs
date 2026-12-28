using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class AnketVeSigortaEkGun : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SgkEkGun",
                table: "StajBasvurulari",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "SgkEkGunNedeni",
                table: "StajBasvurulari",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IsyeriAnketleri",
                columns: table => new
                {
                    AnketID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BasvuruID = table.Column<int>(type: "int", nullable: false),
                    Ilgi = table.Column<byte>(type: "tinyint", nullable: false),
                    Ogrenme = table.Column<byte>(type: "tinyint", nullable: false),
                    Ortam = table.Column<byte>(type: "tinyint", nullable: false),
                    Tavsiye = table.Column<byte>(type: "tinyint", nullable: false),
                    Gorus = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Tarih = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IsyeriAnketleri", x => x.AnketID);
                    table.CheckConstraint("CK_Anket_Ilgi", "[Ilgi] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Anket_Ogrenme", "[Ogrenme] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Anket_Ortam", "[Ortam] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_Anket_Tavsiye", "[Tavsiye] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_IsyeriAnketleri_StajBasvurulari_BasvuruID",
                        column: x => x.BasvuruID,
                        principalTable: "StajBasvurulari",
                        principalColumn: "BasvuruID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Basvuru_SgkEkGun",
                table: "StajBasvurulari",
                sql: "[SgkEkGun] BETWEEN 0 AND 60");

            migrationBuilder.CreateIndex(
                name: "IX_IsyeriAnketleri_BasvuruID",
                table: "IsyeriAnketleri",
                column: "BasvuruID",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IsyeriAnketleri");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Basvuru_SgkEkGun",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkEkGun",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "SgkEkGunNedeni",
                table: "StajBasvurulari");
        }
    }
}
