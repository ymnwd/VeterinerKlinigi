using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Web.Models;

// Sisteme giriş yapan kullanıcı (Admin, Veteriner veya Üye).
// Identity'nin hazır IdentityUser sınıfını genişletip ad soyad ekliyoruz.
public class ApplicationUser : IdentityUser
{
    [Required, StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Bir üyenin birden fazla evcil hayvanı olabilir.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();
}
