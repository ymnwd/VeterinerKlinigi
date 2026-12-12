using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Kliniğin çalışma saatleri. Haftanın 7 günü hazır olduğu için
// ekleme ve silme yoktur; admin günleri düzenler veya kapalı yapar.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class CalismaSaatiController(ICalismaSaatiService servis) : Controller
{
    public async Task<IActionResult> Index()
    {
        return View(await servis.ListeleAsync());
    }

    public async Task<IActionResult> Edit(int id)
    {
        var saat = await servis.GetirAsync(id);
        return saat == null ? NotFound() : View(saat);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Gun,Acilis,Kapanis,KapaliMi")] KlinikCalismaSaati form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var sonuc = await servis.GuncelleAsync(id, form);
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        if (sonuc.Hata != null)
        {
            ModelState.AddModelError(sonuc.Alan, sonuc.Hata);
            return View(form);
        }

        TempData["Mesaj"] = "Çalışma saatleri güncellendi.";
        return RedirectToAction(nameof(Index));
    }
}
