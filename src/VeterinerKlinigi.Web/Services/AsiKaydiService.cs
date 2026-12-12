using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class AsiKaydiService(
    ApplicationDbContext db,
    IAktifKullanici kullanici,
    IEvcilHayvanService hayvanServisi) : IAsiKaydiService
{
    // Sahiplik kuralını tekrar yazmıyoruz: sadece görülebilen hayvanların aşılarında arıyoruz.
    public Task<AsiKaydi?> GetirAsync(int id)
    {
        return hayvanServisi.Gorunenler()
            .SelectMany(h => h.AsiKayitlari)
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public Task<List<AsiKaydi>> YaklasanlarAsync()
    {
        var kullaniciId = kullanici.Id;
        return db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .Where(a => a.EvcilHayvan!.SahipId == kullaniciId && a.SonrakiDozTarihi != null)
            // Aynı aşı daha sonra tekrar yapıldıysa bu doz tamamlanmıştır, listeleme.
            .Where(a => !db.AsiKayitlari.Any(b =>
                b.EvcilHayvanId == a.EvcilHayvanId
                && b.AsiAdi == a.AsiAdi
                && b.YapildigiTarih > a.YapildigiTarih))
            .OrderBy(a => a.SonrakiDozTarihi)
            .ToListAsync();
    }

    public async Task<IslemSonucu> EkleAsync(AsiKaydi kayit)
    {
        // Kullanıcı bu hayvanı göremiyorsa ona aşı da ekleyemez.
        if (!await hayvanServisi.Gorunenler().AnyAsync(h => h.Id == kayit.EvcilHayvanId))
        {
            return IslemSonucu.Bulunamadi;
        }

        var hata = KontrolEt(kayit);
        if (hata != null)
        {
            return hata;
        }

        db.AsiKayitlari.Add(kayit);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, AsiKaydi form)
    {
        var kayit = await GetirAsync(id);
        if (kayit == null)
        {
            return IslemSonucu.Bulunamadi;
        }

        var hata = KontrolEt(form);
        if (hata != null)
        {
            return hata;
        }

        // EvcilHayvanId değiştirilmez: kayıt başka bir hayvana taşınamaz.
        kayit.AsiAdi = form.AsiAdi;
        kayit.YapildigiTarih = form.YapildigiTarih;
        kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var kayit = await GetirAsync(id);
        if (kayit == null)
        {
            return IslemSonucu.Bulunamadi;
        }

        db.AsiKayitlari.Remove(kayit);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // Tarih kuralları.
    private static IslemSonucu? KontrolEt(AsiKaydi kayit)
    {
        if (kayit.YapildigiTarih > DateOnly.FromDateTime(DateTime.Today))
        {
            return IslemSonucu.Hatali("Aşının yapıldığı tarih gelecekte olamaz.", nameof(kayit.YapildigiTarih));
        }

        if (kayit.SonrakiDozTarihi <= kayit.YapildigiTarih)
        {
            return IslemSonucu.Hatali("Sonraki doz, aşının yapıldığı tarihten sonra olmalıdır.", nameof(kayit.SonrakiDozTarihi));
        }

        return null;
    }
}
