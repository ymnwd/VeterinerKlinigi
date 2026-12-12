using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Kliniğin çalışma saatleri.
public interface ICalismaSaatiService
{
    Task<List<KlinikCalismaSaati>> ListeleAsync();
    Task<KlinikCalismaSaati?> GetirAsync(int id);
    Task<IslemSonucu> GuncelleAsync(int id, KlinikCalismaSaati form);

    Task<KlinikCalismaSaati> GunGetirAsync(DayOfWeek gun);
}
