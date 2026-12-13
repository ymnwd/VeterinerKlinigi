using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Randevu listesindeki filtreler. Boş bırakılan filtre uygulanmaz.
public class RandevuFiltre
{
    public RandevuDurumu? Durum { get; set; }

    [Display(Name = "Veteriner")]
    public int? VeterinerId { get; set; }

    [DataType(DataType.Date)]
    public DateOnly? Tarih { get; set; }
}
