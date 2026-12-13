using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Dtos;

// DTO: API'nin dışarıya verdiği veri. Entity yerine DTO döndürüyoruz ki
// sadece gerekli alanlar gitsin (örn: KullaniciId gibi iç bilgiler gitmesin).
public record VeterinerDto(int Id, string AdSoyad, string UzmanlikAlanlari, List<string> Hizmetler)
{
    // Entity'yi DTO'ya çevirir.
    public static VeterinerDto Olustur(Veteriner v)
    {
        return new VeterinerDto(v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.Hizmetler.Select(h => h.Ad).ToList());
    }
}
