using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Veterinerin haftanın hangi günü, hangi saatler arasında müsait olduğu.
// Randevular yalnızca bu aralıklara alınabilir.
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Lütfen bir veteriner seçin.")]
    [Display(Name = "Veteriner")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Gün zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeOnly BaslangicSaati { get; set; }

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeOnly BitisSaati { get; set; }
}
