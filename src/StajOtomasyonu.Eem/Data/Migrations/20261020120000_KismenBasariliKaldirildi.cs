using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StajOtomasyonu.Web.Data.Migrations
{
    // Bölümde staj sonucu yalnızca "geçti" (Başarılı) veya "kaldı" (Başarısız) olabilir; "Kısmen Başarılı" kaldırıldı.
    // Önceki kurulumlarda kısmen başarılı sayılmış stajlar tamamlanmamış olduğu için Başarısız'a çevrilir
    // (kabul edilen gün 0). Yalnızca veri değişir; model (şema) aynıdır.
    [DbContext(typeof(StajDbContext))]
    [Migration("20261020120000_KismenBasariliKaldirildi")]
    public partial class KismenBasariliKaldirildi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE StajBasvurulari SET Durum = 'Basarisiz', KabulEdilenGunSayisi = 0 WHERE Durum = 'KismenBasarili';
                UPDATE KomisyonKararlari SET Sonuc = 'Basarisiz', KabulEdilenGun = 0 WHERE Sonuc = 'KismenBasarili';
                UPDATE BasvuruDuzenlemeleri SET Durum = 'Basarisiz' WHERE Durum = 'KismenBasarili';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Geri alınamaz: hangi stajın kısmen başarılı olduğu bilgisi korunmaz
        }
    }
}
