using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Admin panelinin giriş sayfası: özet sayılar ve bugünkü randevular.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class PanelController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> kullaniciYonetici,
    IRandevuService randevuServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var sayilar = await randevuServisi.DurumSayilariAsync();
        return View(new PanelModel
        {
            // Hiç bekleyen yoksa sözlükte kayıt olmaz, o zaman 0 döner.
            BekleyenRandevu = sayilar.GetValueOrDefault(RandevuDurumu.Bekliyor),
            Uye = (await kullaniciYonetici.GetUsersInRoleAsync(Roller.Uye)).Count,
            EvcilHayvan = await db.EvcilHayvanlar.CountAsync(),
            Veteriner = await db.Veterinerler.CountAsync(),
            Hizmet = await db.Hizmetler.CountAsync(),
            BugunkuRandevular = await randevuServisi.BugunkulerAsync()
        });
    }
}
