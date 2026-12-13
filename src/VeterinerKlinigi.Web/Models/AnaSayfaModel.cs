namespace VeterinerKlinigi.Web.Models;

// Ana sayfada gösterilecek bilgiler. Sadece kullanıcının rolüyle ilgili kısımlar doldurulur.
public class AnaSayfaModel
{
    // Herkes için
    public List<Hizmet> Hizmetler { get; set; } = [];
    public List<KlinikCalismaSaati> CalismaSaatleri { get; set; } = [];

    // Üye için
    public List<Randevu> YaklasanRandevular { get; set; } = [];
    public List<AsiKaydi> YaklasanAsilar { get; set; } = [];

    // Veteriner için
    public int BekleyenRandevu { get; set; }
    public List<Randevu> BugunkuRandevular { get; set; } = [];
}
