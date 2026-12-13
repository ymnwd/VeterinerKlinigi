using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Dtos;

public record RandevuDto(
    int Id,
    string EvcilHayvan,
    string Hizmet,
    string Veteriner,
    DateTime BaslangicZamani,
    int SureDakika,
    decimal Ucret,
    string Durum,
    string? MuayeneNotu,
    string? RedNedeni)
{
    public static RandevuDto Olustur(Randevu r)
    {
        return new RandevuDto(
            r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.Ad, r.Veteriner!.AdSoyad,
            r.BaslangicZamani, r.SureDakika, r.Ucret, r.Durum.ToString(), r.MuayeneNotu, r.RedNedeni);
    }
}
