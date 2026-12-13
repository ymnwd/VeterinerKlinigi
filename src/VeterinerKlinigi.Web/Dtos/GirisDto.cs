using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Dtos;

// API'den token almak için gönderilen bilgiler.
public class GirisDto
{
    [Required(ErrorMessage = "E-posta zorunludur.")]
    public string Eposta { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Sifre { get; set; } = string.Empty;
}
