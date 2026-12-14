using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Evcil hayvan işlemleri ve yetki kuralları.
// MVC, REST API ve MCP aynı servisi kullansın diye kurallar burada tutulur.
public interface IEvcilHayvanService
{
    // Kullanıcının görebildiği hayvanlar. Üye: kendi hayvanları. Admin ve veteriner: hepsi.
    IQueryable<EvcilHayvan> Gorunenler();

    // Hayvanın bilgilerini değiştirme yetkisi: sahibi veya admin.
    bool DuzenleyebilirMi(EvcilHayvan hayvan);

    Task<List<EvcilHayvan>> BenimkilerAsync();

    // Kullanıcının bu addaki hayvanları (büyük/küçük harf fark etmez).
    Task<List<EvcilHayvan>> AdiylaBulAsync(string ad);

    Task<List<EvcilHayvan>> TumuAsync();
    Task<EvcilHayvan?> GetirAsync(int id);
    Task<IslemSonucu> EkleAsync(HayvanFormModel form);
    Task<IslemSonucu> GuncelleAsync(int id, HayvanFormModel form);
    Task<IslemSonucu> SilAsync(int id);
}
