using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IlanBasvurulari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IlanBasvurulari",
                columns: table => new
                {
                    IlanBasvuruID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    IlanID = table.Column<int>(type: "int", nullable: false),
                    OgrenciID = table.Column<int>(type: "int", nullable: false),
                    Not = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    CvDosyaAdi = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    CvDosyaYolu = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    Durum = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    BasvuruTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CevapTarihi = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CevaplayanSorumluID = table.Column<int>(type: "int", nullable: true),
                    CevapNotu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IlanBasvurulari", x => x.IlanBasvuruID);
                    table.ForeignKey(
                        name: "FK_IlanBasvurulari_IsyeriSorumlulari_CevaplayanSorumluID",
                        column: x => x.CevaplayanSorumluID,
                        principalTable: "IsyeriSorumlulari",
                        principalColumn: "SorumluID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IlanBasvurulari_Ogrenciler_OgrenciID",
                        column: x => x.OgrenciID,
                        principalTable: "Ogrenciler",
                        principalColumn: "OgrenciID",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IlanBasvurulari_StajIlanlari_IlanID",
                        column: x => x.IlanID,
                        principalTable: "StajIlanlari",
                        principalColumn: "IlanID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IlanBasvurulari_CevaplayanSorumluID",
                table: "IlanBasvurulari",
                column: "CevaplayanSorumluID");

            migrationBuilder.CreateIndex(
                name: "IX_IlanBasvurulari_IlanID_OgrenciID",
                table: "IlanBasvurulari",
                columns: new[] { "IlanID", "OgrenciID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_IlanBasvurulari_OgrenciID",
                table: "IlanBasvurulari",
                column: "OgrenciID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IlanBasvurulari");
        }
    }
}
