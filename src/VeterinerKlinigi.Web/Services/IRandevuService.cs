using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Bir veterinerin seçilen gündeki boş saatleri (örn: "09:00", "09:15").
public record UygunSaat(int VeterinerId, string VeterinerAdi, List<string> Saatler);

// Randevu işlemleri, çakışma kontrolü ve yetki kuralları.
public interface IRandevuService
{
    // Admin: hepsi. Veteriner: kendi randevuları. Üye: kendi hayvanlarının randevuları.
    IQueryable<Randevu> Gorunenler();

    // Değiştirme ve iptal yetkisi: hayvanın sahibi veya admin, randevu uygun durumdaysa.
    bool DuzenleyebilirMi(Randevu randevu);
    bool IptalEdebilirMi(Randevu randevu);

    Task<List<Randevu>> BenimkilerAsync();
    Task<List<Randevu>> TumuAsync();
    Task<Randevu?> GetirAsync(int id);

    // Seçilen hizmeti verebilen veterinerler.
    Task<List<Veteriner>> HizmetiVerenlerAsync(int hizmetId);

    // haricRandevuId: düzenlenen randevunun kendi saati dolu sayılmasın diye.
    Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int haricRandevuId = 0);

    Task<IslemSonucu> OlusturAsync(RandevuFormModel form);
    Task<IslemSonucu> GuncelleAsync(int id, RandevuFormModel form);
    Task<IslemSonucu> IptalEtAsync(int id);
}
