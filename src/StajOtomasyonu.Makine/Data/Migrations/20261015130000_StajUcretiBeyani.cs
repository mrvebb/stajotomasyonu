using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    // Öğrencinin staj ücreti alıp almadığı beyanı: alıyorsa dekont yükler ve KPTO bilgilendirilir.
    // Mevcut kayıtlarda dekontu yüklenmiş stajlar "ücret alıyor" sayılır.
    [DbContext(typeof(StajDbContext))]
    [Migration("20261015130000_StajUcretiBeyani")]
    public partial class StajUcretiBeyani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "UcretAliyorMu",
                table: "StajBasvurulari",
                type: "bit",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UcretBeyanTarihi",
                table: "StajBasvurulari",
                type: "datetime2",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE b SET UcretAliyorMu = 1, UcretBeyanTarihi = (SELECT MIN(e.YuklenmeTarihi) FROM StajEvraklari e JOIN EvrakTipleri t ON t.EvrakTipiID = e.EvrakTipiID WHERE e.BasvuruID = b.BasvuruID AND t.Kod = 'DEKONT')
                FROM StajBasvurulari b
                WHERE EXISTS (SELECT 1 FROM StajEvraklari e JOIN EvrakTipleri t ON t.EvrakTipiID = e.EvrakTipiID WHERE e.BasvuruID = b.BasvuruID AND t.Kod = 'DEKONT');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UcretAliyorMu",
                table: "StajBasvurulari");

            migrationBuilder.DropColumn(
                name: "UcretBeyanTarihi",
                table: "StajBasvurulari");
        }
    }
}
