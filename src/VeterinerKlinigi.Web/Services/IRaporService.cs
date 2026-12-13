using VeterinerKlinigi.Web.Dtos;

namespace VeterinerKlinigi.Web.Services;

public interface IRaporService
{
    // Hizmet türüne göre randevu sayısı ve ciro. Tarihler boşsa bütün randevular sayılır.
    Task<List<HizmetRaporuDto>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis);
}
