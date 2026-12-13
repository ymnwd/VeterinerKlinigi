using System.Security.Claims;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Services;

// Kullanıcı bilgisini formdan değil, giriş çerezinden (cookie) veya API token'ından okur.
// Bu yüzden kullanıcı kendini başkası gibi gösteremez.
public class AktifKullanici(IHttpContextAccessor erisim) : IAktifKullanici
{
    private ClaimsPrincipal? Kullanici => erisim.HttpContext?.User;

    public string? Id => Kullanici?.FindFirstValue(ClaimTypes.NameIdentifier);
    public bool AdminMi => Kullanici?.IsInRole(Roller.Admin) ?? false;
    public bool VeterinerMi => Kullanici?.IsInRole(Roller.Veteriner) ?? false;
}
