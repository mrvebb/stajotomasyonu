namespace StajOtomasyonu.Web.Services;

// Üniversite hesabıyla giriş (OpenID Connect). appsettings.json "Sso" bölümünden okunur.
// Bilgi İşlem Daire Başkanlığı uygulamayı kimlik sağlayıcıya (ör. Microsoft Entra ID / OBS SSO) kaydedip
// Authority, ClientId ve ClientSecret değerlerini verdiğinde "Etkin" true yapılır. Varsayılan olarak kapalıdır.
public class SsoAyarlari
{
    public const string Sema = "UniversiteSso";
    public const string HariciSema = "UniversiteSsoHarici";

    public bool Etkin { get; set; }
    public string Ad { get; set; } = "Üniversite hesabı";
    public string? Authority { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }

    // Kullanıcının e-postasının arandığı claim'ler (sırayla). Entra ID'de "preferred_username" / "upn" e-postadır.
    public string[] EpostaClaimleri { get; set; } = ["email", "preferred_username", "upn"];

    public bool EtkinMi => Etkin && !string.IsNullOrWhiteSpace(Authority) && !string.IsNullOrWhiteSpace(ClientId);
}
