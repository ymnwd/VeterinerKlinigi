using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

public class HomeController(
    ApplicationDbContext db,
    IRandevuService randevuServisi,
    IAsiKaydiService asiServisi,
    ICalismaSaatiService calismaSaatiServisi) : Controller
{
    // Ana sayfa role göre değişir.
    public async Task<IActionResult> Index()
    {
        // Admin doğrudan kendi paneline gider.
        if (User.IsInRole(Roller.Admin))
        {
            return RedirectToAction("Index", "Panel", new { area = "Admin" });
        }

        var model = new AnaSayfaModel
        {
            Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync(),
            CalismaSaatleri = await calismaSaatiServisi.ListeleAsync()
        };

        if (User.IsInRole(Roller.Uye))
        {
            // Özet olduğu için sadece ilk 5 kayıt gösterilir.
            model.YaklasanRandevular = (await randevuServisi.YaklasanlarimAsync()).Take(5).ToList();
            model.YaklasanAsilar = (await asiServisi.YaklasanlarAsync()).Take(5).ToList();
        }

        if (User.IsInRole(Roller.Veteriner))
        {
            var sayilar = await randevuServisi.DurumSayilariAsync();
            model.BekleyenRandevu = sayilar.GetValueOrDefault(RandevuDurumu.Bekliyor);
            model.BugunkuRandevular = await randevuServisi.BugunkulerAsync();
        }

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
