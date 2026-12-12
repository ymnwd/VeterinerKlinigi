using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Kliniğin bir gündeki çalışma saatleri. Her gün için tek kayıt vardır (toplam 7).
public class KlinikCalismaSaati
{
    public int Id { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeOnly Acilis { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeOnly Kapanis { get; set; }

    // İşaretliyse klinik o gün hiç açılmaz, saatler dikkate alınmaz.
    [Display(Name = "Bu gün kapalı")]
    public bool KapaliMi { get; set; }

    // Verilen aralıkta klinik açıksa null, değilse nedenini döner.
    public string? KapaliNedeni(TimeOnly baslangic, TimeOnly bitis)
    {
        if (KapaliMi)
        {
            return $"Klinik {Gunler.Ad(Gun)} günü kapalıdır.";
        }

        if (baslangic < Acilis || bitis > Kapanis)
        {
            return $"Klinik {Gunler.Ad(Gun)} günü {Acilis:HH:mm} - {Kapanis:HH:mm} arasında açıktır.";
        }

        return null;
    }
}
