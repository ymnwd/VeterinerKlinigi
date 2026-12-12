namespace VeterinerKlinigi.Web.Services;

// Şu anda giriş yapmış kullanıcının bilgileri.
public interface IAktifKullanici
{
    string? Id { get; }
    bool AdminMi { get; }
    bool VeterinerMi { get; }
}
