using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StajOtomasyonu.Web.Data;

namespace StajOtomasyonu.Web.Components;

// Anasayfa ve öğrenci panelindeki "Dosyalar" kartı
public class BelgelerViewComponent(StajDbContext db) : ViewComponent
{
    // Kategori veritabanında metin olarak tutulduğu için sıralama bellekte, enum sırasına göre yapılır
    // (Yönergeler → Formlar → Rapor şablonları)
    public async Task<IViewComponentResult> InvokeAsync() =>
        View((await db.Belgeler.Where(b => b.YayindaMi).AsNoTracking().ToListAsync())
            .OrderBy(b => (int)b.Kategori).ThenBy(b => b.Sira).ThenBy(b => b.Baslik).ToList());
}
