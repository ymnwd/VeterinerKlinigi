using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account;

// Giriş sayfası. Identity'nin hazır Login sayfasının yerine geçer.
[AllowAnonymous]
public class LoginModel(SignInManager<ApplicationUser> girisYonetici) : PageModel
{
    // Formdan gelen veriler bu nesneye doldurulur.
    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Girişten sonra dönülecek sayfa.
    public string? ReturnUrl { get; set; }

    // Formdaki alanlar ve doğrulama kuralları.
    public class InputModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Eposta { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;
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

        // E-posta ve şifreyi kontrol et, doğruysa oturumu aç (kullanıcı adı e-postadır).
        var sonuc = await girisYonetici.PasswordSignInAsync(
            Input.Eposta, Input.Sifre, isPersistent: false, lockoutOnFailure: false);

        // Kullanıcı hesabında iki adımlı doğrulamayı açtıysa kod sayfasına git.
        if (sonuc.RequiresTwoFactor)
        {
            return RedirectToPage("./LoginWith2fa", new { returnUrl });
        }

        if (!sonuc.Succeeded)
        {
            // Hangisinin yanlış olduğunu söylemiyoruz, böylece kayıtlı e-postalar anlaşılmaz.
            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return Page();
        }

        // LocalRedirect başka sitelere yönlendirmeyi engeller.
        return LocalRedirect(returnUrl ?? "~/");
    }
}
