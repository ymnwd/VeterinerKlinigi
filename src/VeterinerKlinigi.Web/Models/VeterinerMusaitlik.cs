using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Veterinerin haftanın hangi günü, hangi saatler arasında müsait olduğu.
// Randevular yalnızca bu aralıklara alınabilir.
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }
}
