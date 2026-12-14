using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class EvcilHayvanService(
    ApplicationDbContext db,
    IAktifKullanici kullanici,
    IFotografService fotografServisi) : IEvcilHayvanService
{
    // SAHİPLİK KURALI: bütün sorgular buradan başlar.
    // Üye, adres çubuğunda id'yi değiştirse bile başkasının hayvanına ulaşamaz.
    public IQueryable<EvcilHayvan> Gorunenler()
    {
        if (kullanici.AdminMi || kullanici.VeterinerMi)
        {
            return db.EvcilHayvanlar;
        }

        var kullaniciId = kullanici.Id;
        return db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
    }

    public bool DuzenleyebilirMi(EvcilHayvan hayvan)
    {
        return kullanici.AdminMi || hayvan.SahipId == kullanici.Id;
    }

    public Task<List<EvcilHayvan>> BenimkilerAsync()
    {
        var kullaniciId = kullanici.Id;
        return db.EvcilHayvanlar
            .Where(h => h.SahipId == kullaniciId)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    public async Task<List<EvcilHayvan>> AdiylaBulAsync(string ad)
    {
        // Karşılaştırma C# tarafında yapılır: SQLite Türkçe harfleri (İ/i, Ş/ş) eşleştiremez.
        var turkce = CultureInfo.GetCultureInfo("tr-TR");
        var benimkiler = await BenimkilerAsync();
        return benimkiler
            .Where(h => string.Compare(h.Ad.Trim(), ad.Trim(), turkce, CompareOptions.IgnoreCase) == 0)
            .ToList();
    }

    public Task<List<EvcilHayvan>> TumuAsync()
    {
        return Gorunenler()
            .Include(h => h.Sahip)
            .OrderBy(h => h.Ad)
            .ToListAsync();
    }

    // Kayıt yoksa veya kullanıcı göremiyorsa null döner.
    public Task<EvcilHayvan?> GetirAsync(int id)
    {
        return Gorunenler()
            .Include(h => h.Sahip)
            .Include(h => h.AsiKayitlari)
            .FirstOrDefaultAsync(h => h.Id == id);
    }

    public async Task<IslemSonucu> EkleAsync(HayvanFormModel form)
    {
        if (kullanici.Id == null)
        {
            return IslemSonucu.Bulunamadi;
        }

        var hata = await KontrolEtAsync(form);
        if (hata != null)
        {
            return hata;
        }

        // Sahibi, giriş yapan kullanıcıdır.
        var hayvan = new EvcilHayvan { SahipId = kullanici.Id };
        FormuAktar(form, hayvan);
        if (form.Fotograf != null)
        {
            hayvan.FotografYolu = await fotografServisi.KaydetAsync(form.Fotograf);
        }

        db.EvcilHayvanlar.Add(hayvan);
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, HayvanFormModel form)
    {
        var hayvan = await GetirAsync(id);
        if (hayvan == null || !DuzenleyebilirMi(hayvan))
        {
            return IslemSonucu.Bulunamadi;
        }

        var hata = await KontrolEtAsync(form);
        if (hata != null)
        {
            return hata;
        }

        FormuAktar(form, hayvan);

        // Yeni fotoğraf seçildiyse eskisinin yerine geçer.
        string? eskiFotograf = null;
        if (form.Fotograf != null)
        {
            eskiFotograf = hayvan.FotografYolu;
            hayvan.FotografYolu = await fotografServisi.KaydetAsync(form.Fotograf);
        }

        await db.SaveChangesAsync();
        fotografServisi.Sil(eskiFotograf);
        return IslemSonucu.Tamam;
    }

    public async Task<IslemSonucu> SilAsync(int id)
    {
        var hayvan = await GetirAsync(id);
        if (hayvan == null || !DuzenleyebilirMi(hayvan))
        {
            return IslemSonucu.Bulunamadi;
        }

        if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id))
        {
            return IslemSonucu.Hatali("Bu hayvana ait randevular olduğu için silinemez.");
        }

        // Aşı kayıtları hayvanla birlikte silinir (cascade).
        db.EvcilHayvanlar.Remove(hayvan);
        await db.SaveChangesAsync();
        fotografServisi.Sil(hayvan.FotografYolu);
        return IslemSonucu.Tamam;
    }

    // Formdaki basit kuralların dışında kalan iş kuralları.
    private async Task<IslemSonucu?> KontrolEtAsync(HayvanFormModel form)
    {
        if (form.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
        {
            return IslemSonucu.Hatali("Doğum tarihi gelecekte olamaz.", nameof(form.DogumTarihi));
        }

        if (form.Fotograf != null)
        {
            var mesaj = await fotografServisi.KontrolEtAsync(form.Fotograf);
            if (mesaj != null)
            {
                return IslemSonucu.Hatali(mesaj, nameof(form.Fotograf));
            }
        }

        return null;
    }

    private static void FormuAktar(HayvanFormModel form, EvcilHayvan hayvan)
    {
        hayvan.Ad = form.Ad;
        hayvan.Tur = form.Tur;
        hayvan.Irk = form.Irk;
        // [Required] olduğu için buraya gelindiğinde bu alanlar doludur.
        hayvan.DogumTarihi = form.DogumTarihi!.Value;
        hayvan.Kilo = form.Kilo!.Value;
    }
}
