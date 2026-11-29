using StajOtomasyonu.Web.Models.Entities;

namespace StajOtomasyonu.Web.Models.ViewModels;

// Evrak listesinde hangi işlem butonlarının görüneceği role göre belirlenir
public record EvrakListesiModel(
    StajBasvurusu Basvuru,
    bool OgrenciSilebilir = false,
    bool KomisyonInceleyebilir = false,
    bool AsilTeslimIsaretlenebilir = false,
    IReadOnlyCollection<int>? SilinebilirTipIdleri = null);

public record DefterListesiModel(StajBasvurusu Basvuru, bool Daraltilmis = true);
