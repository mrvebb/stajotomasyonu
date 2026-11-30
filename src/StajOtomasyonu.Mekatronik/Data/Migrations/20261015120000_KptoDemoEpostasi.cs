using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    // Önceki kurulumlarda SGK sorumlusu demo hesabı "fakulte.sekreterlik@selcuk.edu.tr" adresiyle açılmıştı.
    // Sigorta işlemleri KPTO'ya taşındığı için bu hesap yeni demo adresine (kpto@selcuk.edu.tr) çevrilir.
    // Yalnızca veri değişir; model (şema) aynıdır.
    [DbContext(typeof(StajDbContext))]
    [Migration("20261015120000_KptoDemoEpostasi")]
    public partial class KptoDemoEpostasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Kullanicilar SET Email = 'kpto@selcuk.edu.tr'
                WHERE Email = 'fakulte.sekreterlik@selcuk.edu.tr' AND Rol = 'Kpto'
                  AND NOT EXISTS (SELECT 1 FROM Kullanicilar WHERE Email = 'kpto@selcuk.edu.tr');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE Kullanicilar SET Email = 'fakulte.sekreterlik@selcuk.edu.tr'
                WHERE Email = 'kpto@selcuk.edu.tr' AND Rol = 'Kpto'
                  AND NOT EXISTS (SELECT 1 FROM Kullanicilar WHERE Email = 'fakulte.sekreterlik@selcuk.edu.tr');
                """);
        }
    }
}
