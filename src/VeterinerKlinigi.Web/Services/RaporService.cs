using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class RaporService(ApplicationDbContext db) : IRaporService
{
    public async Task<List<HizmetRaporuDto>> HizmetRaporuAsync(DateOnly? baslangic, DateOnly? bitis)
    {
        var sorgu = db.Randevular.Where(r =>
            r.Durum != RandevuDurumu.IptalEdildi && r.Durum != RandevuDurumu.Reddedildi);

        if (baslangic != null)
        {
            var ilkAn = baslangic.Value.ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= ilkAn);
        }

        if (bitis != null)
        {
            // Bitiş günü de dahil olsun diye ertesi günün başlangıcından öncesi alınır.
            var sonAn = bitis.Value.AddDays(1).ToDateTime(TimeOnly.MinValue);
            sorgu = sorgu.Where(r => r.BaslangicZamani < sonAn);
        }

        // GroupBy: randevuları hizmete göre gruplar, her grup için sayı ve toplam hesaplar.
        var satirlar = await sorgu
            .GroupBy(r => r.Hizmet!.Ad)
            .Select(g => new HizmetRaporuDto(
                g.Key,
                g.Count(),
                g.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                g.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)))
            .ToListAsync();

        return satirlar.OrderByDescending(s => s.Ciro).ThenBy(s => s.Hizmet).ToList();
    }
}
