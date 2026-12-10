using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account;

// Üye olma sayfası. Identity'nin hazır Register sayfasının yerine geçer.
[AllowAnonymous]
public class RegisterModel(
    UserManager<ApplicationUser> kullaniciYonetici,
    SignInManager<ApplicationUser> girisYonetici) : PageModel
{
    // Formdan gelen veriler bu nesneye doldurulur.
    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Kayıttan sonra dönülecek sayfa.
    public string? ReturnUrl { get; set; }

    // Formdaki alanlar ve doğrulama kuralları.
    public class InputModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Sifre), ErrorMessage = "Şifreler birbiriyle aynı değil.")]
        [Display(Name = "Şifre Tekrar")]
        public string SifreTekrar { get; set; } = string.Empty;
    }

    // Sayfa ilk açıldığında çalışır.
    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    // Form gönderildiğinde çalışır.
    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;

        // Sunucu (server) tarafı doğrulama: hata varsa formu tekrar göster.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Aynı e-posta ile ikinci kez üye olunmasın.
        if (await kullaniciYonetici.FindByEmailAsync(Input.Eposta) != null)
        {
            ModelState.AddModelError(string.Empty, "Bu e-posta adresi zaten kayıtlı.");
            return Page();
        }

        // Kullanıcıyı oluştur (kullanıcı adı olarak e-posta kullanılır).
        var kullanici = new ApplicationUser
        {
            UserName = Input.Eposta,
            Email = Input.Eposta,
            AdSoyad = Input.AdSoyad
        };
        var sonuc = await kullaniciYonetici.CreateAsync(kullanici, Input.Sifre);

        // Kullanıcı oluştuysa Uye rolünü ver.
        if (sonuc.Succeeded)
        {
            sonuc = await kullaniciYonetici.AddToRoleAsync(kullanici, Roller.Uye);
        }

        // Bir hata çıktıysa hataları formda göster.
        if (!sonuc.Succeeded)
        {
            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }
            return Page();
        }

        // Oturumu aç ve yönlendir. LocalRedirect başka sitelere yönlendirmeyi engeller.
        await girisYonetici.SignInAsync(kullanici, isPersistent: false);
        return LocalRedirect(returnUrl ?? "~/");
    }
}
