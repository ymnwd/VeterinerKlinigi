namespace VeterinerKlinigi.Web.Services;

public class FotografService(IWebHostEnvironment ortam) : IFotografService
{
    private const long EnFazlaBoyut = 2 * 1024 * 1024; // 2 MB
    private const string Klasor = "/uploads/hayvanlar/";

    public async Task<string?> KontrolEtAsync(IFormFile dosya)
    {
        if (dosya.Length > EnFazlaBoyut)
        {
            return "Fotoğraf en fazla 2 MB olabilir.";
        }

        // Dosyanın ilk 12 baytını oku. Uzantı kolayca değiştirilebilir,
        // ama gerçek resim dosyaları her zaman belirli baytlarla başlar.
        var bas = new byte[12];
        await using var akis = dosya.OpenReadStream();
        await akis.ReadAtLeastAsync(bas, bas.Length, throwOnEndOfStream: false);

        var uygun = Path.GetExtension(dosya.FileName).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => bas[0] == 0xFF && bas[1] == 0xD8 && bas[2] == 0xFF,
            ".png" => bas[0] == 0x89 && bas[1] == 'P' && bas[2] == 'N' && bas[3] == 'G',
            // webp dosyası "RIFF" ile başlar, 8. bayttan sonra "WEBP" yazar.
            ".webp" => bas[0] == 'R' && bas[1] == 'I' && bas[2] == 'F' && bas[3] == 'F'
                && bas[8] == 'W' && bas[9] == 'E' && bas[10] == 'B' && bas[11] == 'P',
            _ => false
        };
        return uygun ? null : "Sadece jpg, png veya webp resim yükleyebilirsiniz.";
    }

    public async Task<string> KaydetAsync(IFormFile dosya)
    {
        // Guid: benzersiz dosya adı. Kullanıcının verdiği ad kullanılmaz.
        var ad = Guid.NewGuid() + Path.GetExtension(dosya.FileName).ToLowerInvariant();
        var klasorYolu = DiskYolu(Klasor);
        Directory.CreateDirectory(klasorYolu);

        await using var hedef = File.Create(Path.Combine(klasorYolu, ad));
        await dosya.CopyToAsync(hedef);
        return Klasor + ad;
    }

    public void Sil(string? yol)
    {
        if (yol != null)
        {
            File.Delete(DiskYolu(yol));
        }
    }

    // Web adresini (/uploads/...) bilgisayardaki klasör yoluna çevirir.
    private string DiskYolu(string yol) => Path.Combine(ortam.WebRootPath, yol.TrimStart('/'));
}
