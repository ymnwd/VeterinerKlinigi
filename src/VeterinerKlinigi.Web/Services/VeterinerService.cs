using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class VeterinerService(ApplicationDbContext db) : IVeterinerService
{
    public Task<List<Veteriner>> ListeleAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        // Sorgu adım adım kurulur, ToListAsync çağrılınca veritabanında çalışır.
        IQueryable<Veteriner> sorgu = db.Veterinerler.Include(v => v.Hizmetler);

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            // Like: büyük/küçük harfe bakmadan içinde geçeni arar.
            sorgu = sorgu.Where(v => EF.Functions.Like(v.UzmanlikAlanlari, $"%{uzmanlik}%"));
        }

        if (hizmetId != null)
        {
            sorgu = sorgu.Where(v => v.Hizmetler.Any(h => h.Id == hizmetId));
        }

        return sorgu.OrderBy(v => v.AdSoyad).ToListAsync();
    }

    public Task<Veteriner?> GetirAsync(int id)
    {
        return db.Veterinerler.Include(v => v.Hizmetler).FirstOrDefaultAsync(v => v.Id == id);
    }

    public Task<List<Hizmet>> HizmetleriListeleAsync()
    {
        return db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
    }

    public Task<bool> HizmetVarMiAsync(int hizmetId)
    {
        return db.Hizmetler.AnyAsync(h => h.Id == hizmetId);
    }
}
