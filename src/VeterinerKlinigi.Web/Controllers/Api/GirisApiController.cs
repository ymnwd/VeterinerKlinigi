using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Tarayıcı dışındaki programlar (Postman, yapay zekâ asistanı vb.) buradan token alır.
// Token sonraki isteklerde "Authorization: Bearer ..." başlığıyla gönderilir.
[ApiController]
[Route("api/giris")]
public class GirisApiController(
    UserManager<ApplicationUser> kullaniciYonetici,
    SignInManager<ApplicationUser> girisYonetici) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Giris(GirisDto dto)
    {
        var kullanici = await kullaniciYonetici.FindByEmailAsync(dto.Eposta);
        if (kullanici == null)
        {
            return HataliGiris();
        }

        // lockoutOnFailure: çok sayıda yanlış denemede hesap geçici olarak kilitlenir.
        var sonuc = await girisYonetici.CheckPasswordSignInAsync(kullanici, dto.Sifre, lockoutOnFailure: true);
        if (!sonuc.Succeeded)
        {
            return HataliGiris();
        }

        // Kullanıcının kimliğini ve rollerini içeren token üretilir (200 OK).
        var kimlik = await girisYonetici.CreateUserPrincipalAsync(kullanici);
        return SignIn(kimlik, IdentityConstants.BearerScheme);
    }

    // E-postanın kayıtlı olup olmadığı anlaşılmasın diye iki durumda da aynı cevap (401).
    private ObjectResult HataliGiris()
    {
        return Problem("E-posta veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized);
    }
}
