using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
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

    public bool OnaylayabilirMi(Randevu randevu)
    {
        return YonetebilirMi(randevu)
            && randevu.Durum == RandevuDurumu.Bekliyor;
    }

    // Onaylanmış randevu, saati gelince tamamlanır. Tamamlanmış olanın notu düzeltilebilir.
    public bool MuayeneGirebilirMi(Randevu randevu)
    {
        return YonetebilirMi(randevu)
            && (randevu.Durum == RandevuDurumu.Tamamlandi
                || (randevu.Durum == RandevuDurumu.Onaylandi && randevu.BaslangicZamani <= DateTime.Now));
    }

    // Admin bütün randevuları, veteriner sadece kendisine alınanları yönetir.
    private bool YonetebilirMi(Randevu randevu)
    {
        return kullanici.AdminMi
            || (kullanici.Id != null && randevu.Veteriner!.KullaniciId == kullanici.Id);
    }

    public Task<List<Randevu>> BenimkilerAsync()
    {
        var kullaniciId = kullanici.Id;
        return Bilgileriyle(db.Randevular)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<List<Randevu>> ListeleAsync(RandevuFiltre filtre)
    {
        return Filtrele(Gorunenler(), filtre).ToListAsync();
    }

    public Task<List<Randevu>> YonetilenlerAsync(RandevuFiltre filtre)
    {
        return Filtrele(Yonetilenler(), filtre).ToListAsync();
    }

    private static IQueryable<Randevu> Filtrele(IQueryable<Randevu> randevular, RandevuFiltre filtre)
    {
        var sorgu = Bilgileriyle(randevular);

        // Sadece doldurulan filtreler sorguya eklenir.
        if (filtre.Durum != null)
        {
            sorgu = sorgu.Where(r => r.Durum == filtre.Durum);
        }

        if (filtre.VeterinerId != null)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == filtre.VeterinerId);
        }

        if (filtre.Tarih != null)
        {
            var gunBasi = filtre.Tarih.Value.ToDateTime(TimeOnly.MinValue);
            var gunSonu = gunBasi.AddDays(1);
            sorgu = sorgu.Where(r => r.BaslangicZamani >= gunBasi && r.BaslangicZamani < gunSonu);
        }

        return sorgu.OrderByDescending(r => r.BaslangicZamani);
    }

    // Her durumda kaç randevu olduğunu sayar (LINQ GroupBy).
    public Task<Dictionary<RandevuDurumu, int>> DurumSayilariAsync()
    {
        return Yonetilenler()
            .GroupBy(r => r.Durum)
            .Select(g => new { Durum = g.Key, Sayi = g.Count() })
            .ToDictionaryAsync(x => x.Durum, x => x.Sayi);
    }

    public Task<List<Randevu>> YaklasanlarimAsync()
    {
        var kullaniciId = kullanici.Id;
        var simdi = DateTime.Now;
        return Bilgileriyle(db.Randevular)
            .Where(r => r.EvcilHayvan!.SahipId == kullaniciId && r.BaslangicZamani > simdi
                && (r.Durum == RandevuDurumu.Bekliyor || r.Durum == RandevuDurumu.Onaylandi))
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<List<Randevu>> BugunkulerAsync()
    {
        var bugun = DateTime.Today;
        var yarin = bugun.AddDays(1);
        return Bilgileriyle(Yonetilenler())
            .Where(r => r.BaslangicZamani >= bugun && r.BaslangicZamani < yarin
                && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
            .OrderBy(r => r.BaslangicZamani)
            .ToListAsync();
    }

    public Task<bool> VeterinerKaydiVarMiAsync()
    {
        var kullaniciId = kullanici.Id;
        return db.Veterinerler.AnyAsync(v => kullaniciId != null && v.KullaniciId == kullaniciId);
    }

    private IQueryable<Randevu> Yonetilenler()
    {
        if (kullanici.AdminMi)
        {
            return db.Randevular;
        }

        var kullaniciId = kullanici.Id;
        return db.Randevular.Where(r => kullaniciId != null && r.Veteriner!.KullaniciId == kullaniciId);
    }

    // Hayvanı görebilen herkes muayene geçmişini de görür.
    public Task<List<Randevu>> MuayeneGecmisiAsync(int hayvanId)
    {
        return hayvanServisi.Gorunenler()
            .Where(h => h.Id == hayvanId)
            .SelectMany(h => h.Randevular)
            .Include(r => r.Hizmet)
            .Include(r => r.Veteriner)
            .Where(r => r.Durum == RandevuDurumu.Tamamlandi)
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

    public async Task<IslemSonucu> OlusturAsync(RandevuFormModel form)
    {
        await using var islem = await IslemBaslatAsync();

        // Yeni randevu her zaman "Bekliyor" durumunda başlar.
        var randevu = new Randevu { Durum = RandevuDurumu.Bekliyor };
        var hata = await FormuUygulaAsync(randevu, form);
        if (hata != null)
        {
            return hata;
        }

        db.Randevular.Add(randevu);
        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Eklendi(randevu.Id);
    }

    public Task<IslemSonucu> GuncelleAsync(int id, RandevuFormModel form)
    {
        return DegistirAsync(id, async randevu =>
        {
            if (!hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!))
            {
                return IslemSonucu.Bulunamadi;
            }

            if (!DuzenleyebilirMi(randevu))
            {
                return IslemSonucu.Hatali("Sadece bekleyen randevular değiştirilebilir.");
            }

            return await FormuUygulaAsync(randevu, form);
        });
    }

    public Task<IslemSonucu> IptalEtAsync(int id)
    {
        return DegistirAsync(id, randevu =>
        {
            if (!hayvanServisi.DuzenleyebilirMi(randevu.EvcilHayvan!))
            {
                return Sonuc(IslemSonucu.Bulunamadi);
            }

            if (!IptalEdebilirMi(randevu))
            {
                return Sonuc(IslemSonucu.Hatali("Bu randevu artık iptal edilemez."));
            }

            // Kayıt silinmez, sadece durumu değişir. Böylece geçmiş korunur.
            randevu.Durum = RandevuDurumu.IptalEdildi;
            return Sonuc(null);
        });
    }

    public Task<IslemSonucu> OnaylaAsync(int id)
    {
        return DegistirAsync(id, randevu =>
        {
            var hata = OnayYetkisiniKontrolEt(randevu);
            if (hata == null && randevu.BaslangicZamani <= DateTime.Now)
            {
                hata = IslemSonucu.Hatali("Saati geçmiş bir randevu onaylanamaz.");
            }

            if (hata == null)
            {
                randevu.Durum = RandevuDurumu.Onaylandi;
            }

            return Sonuc(hata);
        });
    }

    public Task<IslemSonucu> ReddetAsync(int id, RedFormModel form)
    {
        return DegistirAsync(id, randevu =>
        {
            var hata = OnayYetkisiniKontrolEt(randevu);
            if (hata == null)
            {
                randevu.Durum = RandevuDurumu.Reddedildi;
                randevu.RedNedeni = form.RedNedeni;
            }

            return Sonuc(hata);
        });
    }

    // Onaylama ve reddetmede ortak kontrol. Sorun yoksa null döner.
    private IslemSonucu? OnayYetkisiniKontrolEt(Randevu randevu)
    {
        if (!YonetebilirMi(randevu))
        {
            return IslemSonucu.Bulunamadi;
        }

        return OnaylayabilirMi(randevu)
            ? null
            : IslemSonucu.Hatali("Sadece bekleyen randevular onaylanabilir veya reddedilebilir.");
    }

    // Randevuyu tamamlandı yapar ve muayene notunu kaydeder.
    public Task<IslemSonucu> MuayeneKaydetAsync(int id, MuayeneFormModel form)
    {
        return DegistirAsync(id, randevu =>
        {
            if (!YonetebilirMi(randevu))
            {
                return Sonuc(IslemSonucu.Bulunamadi);
            }

            if (!MuayeneGirebilirMi(randevu))
            {
                return Sonuc(IslemSonucu.Hatali("Sadece onaylanmış ve saati gelmiş randevular tamamlanabilir."));
            }

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = form.MuayeneNotu;
            return Sonuc(null);
        });
    }

    // Kalıcı silme: sadece admin.
    public Task<IslemSonucu> SilAsync(int id)
    {
        return DegistirAsync(id, randevu =>
        {
            if (!kullanici.AdminMi)
            {
                return Sonuc(IslemSonucu.Bulunamadi);
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi)
            {
                return Sonuc(IslemSonucu.Hatali("Tamamlanan randevu hayvanın muayene geçmişidir, silinemez."));
            }

            db.Randevular.Remove(randevu);
            return Sonuc(null);
        });
    }

    // Mevcut randevuda yapılan bütün değişikliklerin ortak yolu:
    // randevuyu bul, "degisiklik" adımını çalıştır, hata yoksa kaydet.
    private async Task<IslemSonucu> DegistirAsync(int id, Func<Randevu, Task<IslemSonucu?>> degisiklik)
    {
        await using var islem = await IslemBaslatAsync();
        var randevu = await GetirAsync(id);
        if (randevu == null)
        {
            return IslemSonucu.Bulunamadi;
        }

        // Bu arada başkası durumu değiştirmiş olabilir (örn: üye iptal etti), son halini oku.
        await db.Entry(randevu).ReloadAsync();
        var hata = await degisiklik(randevu);
        if (hata != null)
        {
            return hata;
        }

        await db.SaveChangesAsync();
        await islem.CommitAsync();
        return IslemSonucu.Tamam;
    }

    // İçinde await olmayan adımların sonucunu Task'a çevirir.
    private static Task<IslemSonucu?> Sonuc(IslemSonucu? sonuc) => Task.FromResult(sonuc);

    // Transaction: kontrol ile kayıt arasında başka biri aynı saati alamaz
    // veya aynı randevuyu değiştiremez. Diğer istek sırasını bekler.
    private Task<IDbContextTransaction> IslemBaslatAsync()
    {
        return db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
    }

    // Formu kontrol eder, uygunsa değerleri randevuya yazar. Hata yoksa null döner.
    private async Task<IslemSonucu?> FormuUygulaAsync(Randevu randevu, RandevuFormModel form)
    {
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
        return null;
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
