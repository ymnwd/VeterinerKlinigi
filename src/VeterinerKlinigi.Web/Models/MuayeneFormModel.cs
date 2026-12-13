using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Veterinerin randevuyu tamamlarken doldurduğu form.
public class MuayeneFormModel
{
    // Not isteğe bağlıdır, sonradan da eklenebilir.
    [StringLength(2000, ErrorMessage = "Muayene notu en fazla 2000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }
}
