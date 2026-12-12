using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Kliniğin çalışma saatleri ve "klinik açık mı" kuralı.
public interface ICalismaSaatiService
{
    Task<List<KlinikCalismaSaati>> ListeleAsync();
    Task<KlinikCalismaSaati?> GetirAsync(int id);
    Task<IslemSonucu> GuncelleAsync(int id, KlinikCalismaSaati form);

    // Verilen aralıkta klinik açıksa null, değilse nedenini döner.
    Task<string?> AcikMiKontrolEtAsync(DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis);
}
