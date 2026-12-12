using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Aşı kaydı işlemleri. Hayvanı görebilen kişi (sahibi, admin, veteriner) aşılarını yönetebilir.
public interface IAsiKaydiService
{
    Task<AsiKaydi?> GetirAsync(int id);

    // Üyenin kendi hayvanlarının yapılmamış sonraki dozları, tarihe göre sıralı.
    Task<List<AsiKaydi>> YaklasanlarAsync();

    Task<IslemSonucu> EkleAsync(AsiKaydi kayit);
    Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi form);
    Task<IslemSonucu> SilAsync(int id);
}
