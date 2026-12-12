using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Web.Models;

// Klinikte çalışan veteriner hekim.
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Örn: Küçük hayvan, Egzotik hayvan, Cerrahi, Dermatoloji
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(200, ErrorMessage = "Uzmanlık alanı en fazla 200 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanları")]
    public string UzmanlikAlanlari { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    // Veterinerin sisteme giriş yaptığı kullanıcı hesabı (Veteriner rolü).
    [Display(Name = "Kullanıcı Hesabı")]
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
