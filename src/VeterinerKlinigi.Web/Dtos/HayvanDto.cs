using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Dtos;

public record HayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, string Yas, decimal Kilo)
{
    public static HayvanDto Olustur(EvcilHayvan h)
    {
        return new HayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Yas, h.Kilo);
    }
}
