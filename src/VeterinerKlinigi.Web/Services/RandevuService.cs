using System.Data;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

public class RandevuService(
    ApplicationDbContext db,
    IAktifKullanici kullanici,
    IEvcilHayvanService hayvanServisi,
    ICalismaSaatiService calismaSaatiServisi) : IRandevuService
{
    // Boş saatler 15 dakika arayla listelenir.
    private const int SaatAraligi = 15;

    // SAHİPLİK KURALI: bütün sorgular buradan başlar.
    public IQueryable<Randevu> Gorunenler()
    {
        if (kullanici.AdminMi)
        {
            return db.Randevular;
        }

        // Üye kendi hayvanının, veteriner kendisine alınan randevuyu görür.
        var kullaniciId = kullanici.Id;
        return db.Randevular.Where(r =>
            r.EvcilHayvan!.SahipId == kullaniciId
            || (kullaniciId != null && r.Veteriner!.KullaniciId == kullaniciId));
    }

    // Onaylanan veya biten randevu artık değiştirilemez.
    public bool DuzenleyebilirMi(Randevu randevu)
    {
        return hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!)
            && randevu.Durum == RandevuDurumu.Bekliyor;
    }

    // Saati geçmemiş, bekleyen veya onaylanmış randevu iptal edilebilir.
    public bool IptalEdebilirMi(Randevu randevu)
    {
        return hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!)
            && randevu.Durum is RandevuDurumu.Bekliyor or RandevuDurumu.Onaylandi
            && randevu.BaslangicZamani > DateTime.Now;
    }

    public Task<List<Randevu>> BenimkilerAsync()
    {
        var kullaniciId = kullanici.Id;
        return Bilgileriyle(db.Randevular)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<List<Randevu>> TumuAsync()
    {
        return Bilgileriyle(Gorunenler())
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<Randevu?> GetirAsync(int id)
    {
        return Bilgileriyle(Gorunenler()).FirstOrDefaultAsync(r => r.Id == id);
    }

    // Randevuyla birlikte ilişkili kayıtları da getirir.
    private static IQueryable<Randevu> Bilgileriyle(IQueryable<Randevu> sorgu)
    {
        return sorgu
            .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner);
    }

    public Task<List<Veteriner>> HizmetiVerenlerAsync(int hizmetId)
    {
        return db.Veterinerler
            .Include(v => v.Musaitlikler)
            .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
    }

    public async Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int haricRandevuId = 0)
    {
        var hizmet = await db.Hizmetler.FindAsync(hizmetId);
        if (hizmet == null)
        {
            return [];
        }

        var veterinerler = await HizmetiVerenlerAsync(hizmetId);
        var klinikSaati = await calismaSaatiServisi.GunGetirAsync(tarih.DayOfWeek);
        var gununRandevulari = await GununRandevulariAsync(tarih, haricRandevuId);

        var sonuc = new List<UygunSaat>();
        foreach (var veteriner in veterinerler)
        {
            var saatler = new List<string>();
            var gununMusaitlikleri = veteriner.Musaitlikler
                .Where(m => m.Gun == tarih.DayOfWeek)
                .OrderBy(m => m.BaslangicSaati);
            foreach (var musaitlik in gununMusaitlikleri)
            {
                // Müsaitliğin başından sonuna kadar 15'er dakika ilerle, uygun olanları topla.
                var son = tarih.ToDateTime(musaitlik.BitisSaati);
                for (var saat = tarih.ToDateTime(musaitlik.BaslangicSaati); saat < son; saat = saat.AddMinutes(SaatAraligi))
                {
                    if (UygunDegilNedeni(veteriner, klinikSaati, gununRandevulari, saat, hizmet.SureDakika) == null)
                    {
                        saatler.Add(saat.ToString("HH:mm"));
                    }
                }
            }

            if (saatler.Count > 0)
            {
                sonuc.Add(new UygunSaat(veteriner.Id, veteriner.AdSoyad, saatler));
            }
        }

        return sonuc;
    }

    public Task<IslemSonucu> OlusturAsync(RandevuFormModel form)
    {
        // Yeni randevu her zaman "Bekliyor" durumunda başlar.
        var randevu = new Randevu { Durum = RandevuDurumu.Bekliyor };
        db.Randevular.Add(randevu);
        return KontrolEtVeKaydetAsync(randevu, form);
    }

    public async Task<IslemSonucu> GuncelleAsync(int id, RandevuFormModel form)
    {
        var randevu = await GetirAsync(id);
        if (randevu == null || !hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!))
        {
            return IslemSonucu.Bulunamadi;
        }

        if (!DuzenleyebilirMi(randevu))
        {
            return IslemSonucu.Hatali("Sadece bekleyen randevular değiştirilebilir.");
        }

        return await KontrolEtVeKaydetAsync(randevu, form);
    }

    public async Task<IslemSonucu> IptalEtAsync(int id)
    {
        var randevu = await GetirAsync(id);
        if (randevu == null || !hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!))
        {
            return IslemSonucu.Bulunamadi;
        }

        if (!IptalEdebilirMi(randevu))
        {
            return IslemSonucu.Hatali("Bu randevu artık iptal edilemez.");
        }

        // Kayıt silinmez, sadece durumu değişir. Böylece geçmiş korunur.
        randevu.Durum = RandevuDurumu.IptalEdildi;
        await db.SaveChangesAsync();
        return IslemSonucu.Tamam;
    }

    // Ekleme ve güncellemenin ortak kısmı: kuralları kontrol eder, uygunsa kaydeder.
    private async Task<IslemSonucu> KontrolEtVeKaydetAsync(Randevu randevu, RandevuFormModel form)
    {
        // Kontrol ile kayıt arasında başka biri aynı saati alamasın diye
        // ikisini tek bir işlemde (transaction) yapıyoruz.
        await using var islem = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var hayvan = await hayvanServisi.GetirAsync(form.EvcilHayvanId ?? 0);
        if (hayvan == null || !hayvanServisi.DuzenleyebilirMi(hayvan))
        {
            return IslemSonucu.Hatali("Lütfen bir hayvan seçin.", nameof(form.EvcilHayvanId));
        }

        var hizmet = await db.Hizmetler.FindAsync(form.HizmetId);
        if (hizmet == null)
        {
            return IslemSonucu.Hatali("Lütfen bir hizmet seçin.", nameof(form.HizmetId));
        }

        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == form.VeterinerId);
        if (veteriner == null)
        {
            return IslemSonucu.Hatali("Lütfen bir veteriner seçin.", nameof(form.VeterinerId));
        }

        if (!veteriner.Hizmetler.Any(h => h.Id == hizmet.Id))
        {
            return IslemSonucu.Hatali(
                $"{veteriner.AdSoyad}, {hizmet.Ad} hizmetini vermiyor.", nameof(form.VeterinerId));
        }

        // [Required] olduğu için tarih ve saat doludur.
        var tarih = form.Tarih!.Value;
        var baslangic = tarih.ToDateTime(form.Saat!.Value);
        var klinikSaati = await calismaSaatiServisi.GunGetirAsync(tarih.DayOfWeek);
        var gununRandevulari = await GununRandevulariAsync(tarih, randevu.Id);

        var neden = UygunDegilNedeni(veteriner, klinikSaati, gununRandevulari, baslangic, hizmet.SureDakika);
        if (neden != null)
        {
            return IslemSonucu.Hatali(neden, nameof(form.Saat));
        }

        // Aynı hayvan aynı anda iki randevuda olamaz.
        if (gununRandevulari.Any(r => r.EvcilHayvanId == hayvan.Id && Cakisir(r, baslangic, hizmet.SureDakika)))
        {
            return IslemSonucu.Hatali($"{hayvan.Ad} için bu saatte başka bir randevu var.", nameof(form.Saat));
        }

        randevu.EvcilHayvanId = hayvan.Id;
        randevu.HizmetId = hizmet.Id;
        randevu.VeterinerId = veteriner.Id;
        randevu.BaslangicZamani = baslangic;
        // Süre ve ücret o anki hizmetten kopyalanır.
        randevu.SureDakika = hizmet.SureDakika;
        randevu.Ucret = hizmet.Ucret;
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam;
    }

    // UYGUNLUK KURALI: veteriner bu saatte uygunsa null, değilse nedenini döner.
    // Hem boş saat listesinde hem de kayıt sırasında aynı kural kullanılır.
    private static string? UygunDegilNedeni(
        Veteriner veteriner,
        KlinikCalismaSaati klinikSaati,
        List<Randevu> gununRandevulari,
        DateTime baslangic,
        int sureDakika)
    {
        if (baslangic <= DateTime.Now)
        {
            return "Geçmiş bir saate randevu alınamaz.";
        }

        var bitis = baslangic.AddMinutes(sureDakika);
        if (bitis.Date != baslangic.Date)
        {
            return "Randevu gece yarısını geçemez.";
        }

        // 1) Klinik açık mı?
        var ilkSaat = TimeOnly.FromDateTime(baslangic);
        var sonSaat = TimeOnly.FromDateTime(bitis);
        var kapaliNedeni = klinikSaati.KapaliNedeni(ilkSaat, sonSaat);
        if (kapaliNedeni != null)
        {
            return kapaliNedeni;
        }

        // 2) Randevunun tamamı veterinerin müsait olduğu bir aralığa sığıyor mu?
        var musaitlikler = veteriner.Musaitlikler
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToList();
        if (musaitlikler.Count == 0)
        {
            return $"{veteriner.AdSoyad} {Gunler.Ad(baslangic.DayOfWeek)} günü çalışmıyor.";
        }

        if (!musaitlikler.Any(m => m.BaslangicSaati <= ilkSaat && m.BitisSaati >= sonSaat))
        {
            var araliklar = string.Join(", ", musaitlikler.Select(m => $"{m.BaslangicSaati:HH:mm} - {m.BitisSaati:HH:mm}"));
            return $"{veteriner.AdSoyad} bu gün şu saatlerde müsait: {araliklar}. " +
                $"Seçilen hizmet {sureDakika} dakika sürüyor.";
        }

        // 3) Veterinerin başka bir randevusuyla çakışıyor mu?
        var cakisan = gununRandevulari.FirstOrDefault(r =>
            r.VeterinerId == veteriner.Id && Cakisir(r, baslangic, sureDakika));
        if (cakisan != null)
        {
            return $"{veteriner.AdSoyad} {cakisan.BaslangicZamani:HH:mm} - {cakisan.BitisZamani:HH:mm} arasında dolu. " +
                $"Seçilen hizmet {sureDakika} dakika sürüyor.";
        }

        return null;
    }

    // İki randevu çakışır: her biri, diğeri bitmeden önce başlıyorsa.
    private static bool Cakisir(Randevu mevcut, DateTime baslangic, int sureDakika)
    {
        return mevcut.BaslangicZamani < baslangic.AddMinutes(sureDakika)
            && baslangic < mevcut.BitisZamani;
    }

    // O günün geçerli randevuları. Reddedilen ve iptal edilenler saati doldurmaz.
    private Task<List<Randevu>> GununRandevulariAsync(DateOnly tarih, int haricRandevuId)
    {
        var gunBasi = tarih.ToDateTime(TimeOnly.MinValue);
        var gunSonu = gunBasi.AddDays(1);
        return db.Randevular
            .Where(r => r.Id != haricRandevuId
                && r.BaslangicZamani >= gunBasi
                && r.BaslangicZamani < gunSonu
                && r.Durum != RandevuDurumu.Reddedildi
                && r.Durum != RandevuDurumu.IptalEdildi)
            .ToListAsync();
    }
}
