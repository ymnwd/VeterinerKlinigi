using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Dtos;

public record HizmetDto(int Id, string Ad, string? Aciklama, int SureDakika, decimal Ucret)
{
    public static HizmetDto Olustur(Hizmet h)
    {
        return new HizmetDto(h.Id, h.Ad, h.Aciklama, h.SureDakika, h.Ucret);
    }
}
