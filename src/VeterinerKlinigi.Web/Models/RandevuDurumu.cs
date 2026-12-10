namespace VeterinerKlinigi.Web.Models;

// Randevu "Bekliyor" olarak oluşur; Admin veya veteriner onaylar ya da reddeder.
public enum RandevuDurumu
{
    Bekliyor = 0,
    Onaylandi = 1,
    Reddedildi = 2,
    Tamamlandi = 3,
    IptalEdildi = 4
}
