using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class CalismaSaatiService(ApplicationDbContext db) : ICalismaSaatiService
{
    public async Task<List<KlinikCalismaSaati>> ListeleAsync()
    {
        var liste = await db.KlinikCalismaSaatleri.ToListAsync();
        // Pazartesi ilk sırada olsun.
        return liste.OrderBy(s => Array.IndexOf(Gunler.Hepsi, s.Gun)).ToList();
    }

    public async Task<KlinikCalismaSaati?> GetirAsync(int id)
    {
        return await db.KlinikCalismaSaatleri.FindAsync(id);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, KlinikCalismaSaati form)
    {
        var saat = await GetirAsync(id);
        if (saat == null)
        {
            return IslemSonucu.Bulunamadi;
        }

        if (form.Kapanis <= form.Acilis)
        {
            return IslemSonucu.Hatali("Kapanış saati açılış saatinden sonra olmalıdır.", nameof(form.Kapanis));
        }

        // Bir veterinerin müsaitliği yeni saatlerin dışında kalıyorsa izin verme.
        var disaridaKalan = await db.VeterinerMusaitlikleri
            .Include(m => m.Veteriner)
            .FirstOrDefaultAsync(m => m.Gun == saat.Gun
                && (form.KapaliMi || m.BaslangicSaati < form.Acilis || m.BitisSaati > form.Kapanis));
        if (disaridaKalan != null)
        {
            return IslemSonucu.Hatali(
                $"{disaridaKalan.Veteriner!.AdSoyad} bu gün {disaridaKalan.BaslangicSaati:HH:mm} - " +
                $"{disaridaKalan.BitisSaati:HH:mm} arasında müsait görünüyor. Önce müsaitlik kaydını değiştirin.");
        }

        saat.Acilis = form.Acilis;
        saat.Kapanis = form.Kapanis;
        saat.KapaliMi = form.KapaliMi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    public async Task<string?> AcikMiKontrolEtAsync(DayOfWeek gun, TimeOnly baslangic, TimeOnly bitis)
    {
        var saat = await db.KlinikCalismaSaatleri.FirstOrDefaultAsync(s => s.Gun == gun);
        if (saat == null || saat.KapaliMi)
        {
            return $"Klinik {Gunler.Ad(gun)} günü kapalıdır.";
        }

        if (baslangic < saat.Acilis || bitis > saat.Kapanis)
        {
            return $"Klinik {Gunler.Ad(gun)} günü {saat.Acilis:HH:mm} - {saat.Kapanis:HH:mm} arasında açıktır.";
        }

        return null;
    }
}
