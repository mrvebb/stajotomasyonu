using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    /// <inheritdoc />
    public partial class IsYeriYazimi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 1,
                column: "Aciklama",
                value: "İş yerine başvuru için kullanılır (opsiyonel).");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 2,
                column: "Aciklama",
                value: "Öğrenci ve iş yeri tarafından ıslak imzalı doldurulur. Asıl nüshalar staj komisyonuna teslim edilir.");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 8,
                column: "Aciklama",
                value: "GİZLİ. İş yeri sorumlusu sistem üzerinden doldurur; taranmış nüsha da yüklenebilir.");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 11,
                column: "Aciklama",
                value: "İş yerinin stajyere ödediği staj ücretinin banka dekontu. Her ödeme için ayrı yüklenir; KPTO tarafından kontrol edilir.");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 1,
                column: "Aciklama",
                value: "İşyerine başvuru için kullanılır (opsiyonel).");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 2,
                column: "Aciklama",
                value: "Öğrenci ve işyeri tarafından ıslak imzalı doldurulur. Asıl nüshalar staj komisyonuna teslim edilir.");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 8,
                column: "Aciklama",
                value: "GİZLİ. İşyeri sorumlusu sistem üzerinden doldurur; taranmış nüsha da yüklenebilir.");

            migrationBuilder.UpdateData(
                table: "EvrakTipleri",
                keyColumn: "EvrakTipiID",
                keyValue: 11,
                column: "Aciklama",
                value: "İşyerinin stajyere ödediği staj ücretinin banka dekontu. Her ödeme için ayrı yüklenir; KPTO tarafından kontrol edilir.");
        }
    }
}
