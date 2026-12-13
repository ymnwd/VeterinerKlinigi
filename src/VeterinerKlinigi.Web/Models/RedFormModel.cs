using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Randevu reddedilirken doldurulan form.
public class RedFormModel
{
    [StringLength(500, ErrorMessage = "Ret nedeni en fazla 500 karakter olabilir.")]
    [Display(Name = "Ret Nedeni (isteğe bağlı)")]
    public string? RedNedeni { get; set; }
}
