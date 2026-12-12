namespace VeterinerKlinigi.Web.Services;

// Hayvan fotoğraflarını kontrol eder, kaydeder ve siler.
public interface IFotografService
{
    // Dosya uygunsa null, değilse hata mesajı döner.
    Task<string?> KontrolEtAsync(IFormFile dosya);

    // Dosyayı kaydeder ve web adresini döner (örn: /uploads/hayvanlar/....jpg).
    Task<string> KaydetAsync(IFormFile dosya);

    void Sil(string? yol);
}
