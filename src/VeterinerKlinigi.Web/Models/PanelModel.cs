namespace VeterinerKlinigi.Web.Models;

// Admin panelinde gösterilen özet sayılar.
public class PanelModel
{
    public int BekleyenRandevu { get; set; }
    public int Uye { get; set; }
    public int EvcilHayvan { get; set; }
    public int Veteriner { get; set; }
    public int Hizmet { get; set; }
    public List<Randevu> BugunkuRandevular { get; set; } = [];
}
