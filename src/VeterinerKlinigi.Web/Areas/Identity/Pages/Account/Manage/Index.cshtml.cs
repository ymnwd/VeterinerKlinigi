using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Identity.Pages.Account.Manage;

// Hesabım sayfası: kişisel bilgiler, e-posta ve şifre. Identity'nin hazır hesap sayfalarının yerine geçer.
[Authorize]
public class IndexModel(
    UserManager<ApplicationUser> kullaniciYonetici,
    SignInManager<ApplicationUser> girisYonetici) : PageModel
{
    public BilgilerModel Bilgiler { get; set; } = new();
    public EpostaModel Eposta { get; set; } = new();
    public SifreModel Sifre { get; set; } = new();

    // Admin hesabının e-postası sabittir.
    public bool EpostaSabit { get; set; }

    public class BilgilerModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Phone(ErrorMessage = "Geçerli bir telefon numarası girin.")]
        [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
        [Display(Name = "Telefon")]
        public string? Telefon { get; set; }
    }

    public class EpostaModel
    {
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Adres { get; set; } = string.Empty;
    }

    public class SifreModel
    {
        [Required(ErrorMessage = "Mevcut şifre zorunludur.")]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string Mevcut { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yeni şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string Yeni { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Yeni), ErrorMessage = "Şifreler birbiriyle aynı değil.")]
        [Display(Name = "Yeni Şifre Tekrar")]
        public string YeniTekrar { get; set; } = string.Empty;
    }

    // Sayfa ilk açıldığında çalışır.
    public async Task<IActionResult> OnGetAsync()
    {
        var kullanici = await kullaniciYonetici.GetUserAsync(User);
        if (kullanici == null)
        {
            return NotFound();
        }
        FormlariDoldur(kullanici);
        return Page();
    }

    // Ad soyad ve telefonu kaydeder.
    public async Task<IActionResult> OnPostBilgilerAsync(BilgilerModel bilgiler)
    {
        var kullanici = await kullaniciYonetici.GetUserAsync(User);
        if (kullanici == null)
        {
            return NotFound();
        }

        FormlariDoldur(kullanici);
        Bilgiler = bilgiler;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        kullanici.AdSoyad = bilgiler.AdSoyad;
        kullanici.PhoneNumber = bilgiler.Telefon;
        var sonuc = await kullaniciYonetici.UpdateAsync(kullanici);
        return Bitir(sonuc, "Bilgileriniz güncellendi.", "Bilgiler kaydedilemedi.");
    }

    // E-postayı değiştirir. Giriş e-posta ile yapıldığı için kullanıcı adı da değişir.
    public async Task<IActionResult> OnPostEpostaAsync(EpostaModel eposta)
    {
        var kullanici = await kullaniciYonetici.GetUserAsync(User);
        if (kullanici == null)
        {
            return NotFound();
        }

        FormlariDoldur(kullanici);
        // Alan sayfada kapalı olsa da istek elle gönderilebilir, bu yüzden burada da kontrol ediyoruz.
        if (EpostaSabit)
        {
            TempData["Hata"] = "Admin hesabının e-postası değiştirilemez.";
            return RedirectToPage();
        }

        Eposta = eposta;
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Başka bir kullanıcı bu e-postayı kullanıyor mu?
        var digeri = await kullaniciYonetici.FindByEmailAsync(eposta.Adres);
        if (digeri != null && digeri.Id != kullanici.Id)
        {
            ModelState.AddModelError("Eposta.Adres", "Bu e-posta adresi zaten kayıtlı.");
            return Page();
        }

        kullanici.Email = eposta.Adres;
        kullanici.UserName = eposta.Adres;
        var sonuc = await kullaniciYonetici.UpdateAsync(kullanici);
        if (sonuc.Succeeded)
        {
            // Giriş çerezini yeni bilgilerle yenile, oturum açık kalsın.
            await girisYonetici.RefreshSignInAsync(kullanici);
        }
        return Bitir(sonuc, "E-postanız değiştirildi.", "Bu e-posta adresi kullanılamaz.");
    }

    // Mevcut şifre doğruysa yeni şifreyi kaydeder.
    public async Task<IActionResult> OnPostSifreAsync(SifreModel sifre)
    {
        var kullanici = await kullaniciYonetici.GetUserAsync(User);
        if (kullanici == null)
        {
            return NotFound();
        }

        FormlariDoldur(kullanici);
        if (!ModelState.IsValid)
        {
            return Page();
        }

        if (!await kullaniciYonetici.CheckPasswordAsync(kullanici, sifre.Mevcut))
        {
            ModelState.AddModelError("Sifre.Mevcut", "Mevcut şifre hatalı.");
            return Page();
        }

        var sonuc = await kullaniciYonetici.ChangePasswordAsync(kullanici, sifre.Mevcut, sifre.Yeni);
        if (sonuc.Succeeded)
        {
            await girisYonetici.RefreshSignInAsync(kullanici);
        }
        return Bitir(sonuc, "Şifreniz değiştirildi.", "Şifre değiştirilemedi.");
    }

    // Formları kullanıcının kayıtlı bilgileriyle doldurur.
    private void FormlariDoldur(ApplicationUser kullanici)
    {
        Bilgiler = new BilgilerModel { AdSoyad = kullanici.AdSoyad, Telefon = kullanici.PhoneNumber };
        Eposta = new EpostaModel { Adres = kullanici.Email ?? string.Empty };
        EpostaSabit = kullanici.Email == DbSeeder.AdminEposta;
    }

    // Sonuca göre mesaj gösterip sayfayı yeniden açar.
    private IActionResult Bitir(IdentityResult sonuc, string basariMesaji, string hataMesaji)
    {
        TempData[sonuc.Succeeded ? "Mesaj" : "Hata"] = sonuc.Succeeded ? basariMesaji : hataMesaji;
        return RedirectToPage();
    }
}
