using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

// Evcil hayvan sayfaları. Yetki kuralları serviste; burada sadece sonuç gösterilir.
[Authorize]
public class HayvanController(
    IEvcilHayvanService servis,
    IRandevuService randevuServisi) : Controller
{
    // Hayvanlarım: üyenin kendi hayvanları.
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index()
    {
        return View(await servis.BenimkilerAsync());
    }

    // Tüm Hayvanlar: admin ve veteriner için, sahibinin adıyla birlikte.
    [Authorize(Roles = Roller.Admin + "," + Roller.Veteriner)]
    public async Task<IActionResult> Tumu()
    {
        return View(await servis.TumuAsync());
    }

    // Başkasının hayvanı istenirse servis null döner ve 404 gösterilir.
    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await servis.GetirAsync(id);
        if (hayvan == null)
        {
            return NotFound();
        }

        ViewBag.Duzenleyebilir = servis.DuzenleyebilirMi(hayvan);
        ViewBag.Muayeneler = await randevuServisi.MuayeneGecmisiAsync(id);
        return View(hayvan);
    }

    [Authorize(Roles = Roller.Uye)]
    public IActionResult Create()
    {
        return View(new HayvanFormModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Create(HayvanFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var sonuc = await servis.EkleAsync(form);
        if (!sonuc.Basarili)
        {
            return HataGoster(sonuc, form);
        }

        TempData["Mesaj"] = "Hayvan eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await servis.GetirAsync(id);
        if (hayvan == null || !servis.DuzenleyebilirMi(hayvan))
        {
            return NotFound();
        }

        // Veritabanındaki bilgileri forma doldur.
        return View(new HayvanFormModel
        {
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HayvanFormModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var sonuc = await servis.GuncelleAsync(id, form);
        if (!sonuc.Basarili)
        {
            return HataGoster(sonuc, form);
        }

        TempData["Mesaj"] = "Hayvan bilgileri güncellendi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Silmeden önce onay sayfası.
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await servis.GetirAsync(id);
        if (hayvan == null || !servis.DuzenleyebilirMi(hayvan))
        {
            return NotFound();
        }

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var sonuc = await servis.SilAsync(id);
        if (!sonuc.Basarili)
        {
            return HataGoster(sonuc, await servis.GetirAsync(id));
        }

        TempData["Mesaj"] = "Hayvan silindi.";
        // Admin tüm hayvanlar listesine, üye kendi listesine döner.
        return RedirectToAction(User.IsInRole(Roller.Admin) ? nameof(Tumu) : nameof(Index));
    }

    // Kayıt bulunamadıysa 404, kural hatası varsa formu mesajla tekrar gösterir.
    private IActionResult HataGoster(IslemSonucu sonuc, object? model)
    {
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        ModelState.AddModelError(sonuc.Alan, sonuc.Hata!);
        return View(model);
    }
}
