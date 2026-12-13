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

    // Onaylama ve reddetme yetkisi: admin veya randevunun veterineri.
    bool OnaylayabilirMi(Randevu randevu);
    // Tamamlama ve muayene notu yetkisi: admin veya randevunun veterineri.
    bool MuayeneGirebilirMi(Randevu randevu);

    Task<List<Randevu>> BenimkilerAsync();

    // REST API listesi: kullanıcının görebildiği randevular.
    Task<List<Randevu>> ListeleAsync(RandevuFiltre filtre);

    // Yönetim listesi. Admin: hepsi. Veteriner: kendisine alınanlar.
    Task<List<Randevu>> YonetilenlerAsync(RandevuFiltre filtre);
    Task<Dictionary<RandevuDurumu, int>> DurumSayilariAsync();

    // Ana sayfa özetleri: üyenin gelecek randevuları ve yönetilen bugünkü randevular.
    Task<List<Randevu>> YaklasanlarimAsync();
    Task<List<Randevu>> BugunkulerAsync();

    // Bu hesap bir veteriner kaydına bağlı mı?
    Task<bool> VeterinerKaydiVarMiAsync();

    // Hayvanın tamamlanmış randevuları (muayene geçmişi).
    Task<List<Randevu>> MuayeneGecmisiAsync(int hayvanId);

    Task<Randevu?> GetirAsync(int id);

    // Seçilen hizmeti verebilen veterinerler.
    Task<List<Veteriner>> HizmetiVerenlerAsync(int hizmetId);

    // haricRandevuId: düzenlenen randevunun kendi saati dolu sayılmasın diye.
    Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int haricRandevuId = 0);

    Task<IslemSonucu> OlusturAsync(RandevuFormModel form);
    Task<IslemSonucu> GuncelleAsync(int id, RandevuFormModel form);
    Task<IslemSonucu> IptalEtAsync(int id);
    Task<IslemSonucu> OnaylaAsync(int id);
    Task<IslemSonucu> ReddetAsync(int id, RedFormModel form);
    Task<IslemSonucu> MuayeneKaydetAsync(int id, MuayeneFormModel form);
    Task<IslemSonucu> SilAsync(int id);
}
