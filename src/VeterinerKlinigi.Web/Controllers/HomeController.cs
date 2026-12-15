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
    IEvcilHayvanService hayvanServisi,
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
            var randevular = await randevuServisi.YaklasanlarimAsync();
            var asilar = await asiServisi.YaklasanlarAsync();

            // Üstteki özet kartlarının sayıları.
            model.HayvanSayisi = (await hayvanServisi.BenimkilerAsync()).Count;
            model.YaklasanRandevuSayisi = randevular.Count;
            model.OnayBekleyenSayisi = randevular.Count(r => r.Durum == RandevuDurumu.Bekliyor);
            model.GecikenAsiSayisi = asilar.Count(a => a.DozDurumu == DozDurumu.Gecikti);

            // Özet olduğu için sadece ilk 5 kayıt gösterilir.
            model.YaklasanRandevular = randevular.Take(5).ToList();
            model.YaklasanAsilar = asilar.Take(5).ToList();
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
