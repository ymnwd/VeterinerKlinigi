using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Veteriner ve hizmet bilgilerini okuma işlemleri.
public interface IVeterinerService
{
    // Filtreler isteğe bağlıdır: uzmanlık alanında geçen kelime ve verdiği hizmet.
    Task<List<Veteriner>> ListeleAsync(string? uzmanlik = null, int? hizmetId = null);
    Task<Veteriner?> GetirAsync(int id);
    Task<List<Hizmet>> HizmetleriListeleAsync();
    Task<bool> HizmetVarMiAsync(int hizmetId);
}
