using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Klinikte çalışan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Örn: Küçük hayvan, Egzotik hayvan, Cerrahi, Dermatoloji
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200)]
    [Display(Name = "Uzmanlık Alanları")]
    public string UzmanlikAlanlari { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolü).
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
