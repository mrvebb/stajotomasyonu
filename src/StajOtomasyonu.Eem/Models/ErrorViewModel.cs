namespace StajOtomasyonu.Web.Models;

// Hata sayfasında gösterilen bilgiler
public class ErrorViewModel
{
    // Hatanın loglarda bulunabilmesi için istek kimliği
    public string? RequestId { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
