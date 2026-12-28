using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Models.Entities;
using StajOtomasyonu.Web.Models.Enums;

namespace StajOtomasyonu.Web.Data;

// Demo mezunlarının iş yeri anketleri (sunumda kurum sayfalarında örnek görüş görünsün diye, bir kez eklenir).
// Merve'nin Staj 1 anketi bilerek boş bırakılır: anket doldurma sunumda canlı gösterilebilir.
public static class DemoAnketleri
{
    private static readonly (string No, StajAsamasi Asama, byte[] Puan, string Gorus)[] Ornekler =
    [
        ("223301058", StajAsamasi.Staj1, [5, 5, 4, 5], "Sorumlu mühendis her gün zaman ayırdı; gerçek bir projede görev aldım."),
        ("223301058", StajAsamasi.Staj2, [4, 5, 5, 4], "Siber güvenlik ekibinde çok şey öğrendim. İlk hafta biraz yoğundu."),
        ("123301015", StajAsamasi.Staj1, [4, 4, 4, 4], "Masaüstü uygulama geliştirmek isteyenler için iyi bir yer."),
        ("123301015", StajAsamasi.Staj2, [5, 4, 3, 4], "Ekip ilgiliydi, sunucu ve ağ tarafında uygulama yapma fırsatım oldu."),
    ];

    public static async Task EkleAsync(StajDbContext db)
    {
        if (await db.IsyeriAnketleri.AnyAsync() || !await db.Kullanicilar.AnyAsync(k => k.Email == "onur.inan@selcuk.edu.tr")) return;
        foreach (var o in Ornekler)
        {
            var b = await db.StajBasvurulari.FirstOrDefaultAsync(x => x.Ogrenci.OgrenciNo == o.No && x.StajAsamasi == o.Asama && x.Durum == BasvuruDurumu.Basarili);
            if (b is null) continue;
            db.IsyeriAnketleri.Add(new IsyeriAnketi
            {
                BasvuruID = b.BasvuruID, Ilgi = o.Puan[0], Ogrenme = o.Puan[1], Ortam = o.Puan[2], Tavsiye = o.Puan[3],
                Gorus = o.Gorus, Tarih = b.BitisTarihi.ToDateTime(new TimeOnly(17, 0))
            });
        }
        await db.SaveChangesAsync();
    }
}
