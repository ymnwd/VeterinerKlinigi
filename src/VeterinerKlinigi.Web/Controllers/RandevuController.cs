using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

// Randevu sayfaları. Çakışma ve yetki kuralları RandevuService içindedir.
[Authorize]
public class RandevuController(
    IRandevuService servis,
    IEvcilHayvanService hayvanServisi,
    ApplicationDbContext db) : Controller
{
    // Randevularım
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index()
    {
        return View(await servis.BenimkilerAsync());
    }

    // Tüm Randevular: admin için.
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Tumu()
    {
        return View(await servis.TumuAsync());
    }

    // Başkasının randevusu istenirse servis null döner ve 404 gösterilir.
    public async Task<IActionResult> Details(int id)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null)
        {
            return NotFound();
        }

        ViewBag.Duzenleyebilir = servis.DuzenleyebilirMi(randevu);
        ViewBag.IptalEdebilir = servis.IptalEdebilirMi(randevu);
        return View(randevu);
    }

    // Üye kendi hayvanına, admin herkesin hayvanına randevu alabilir.
    // hayvanId: hayvanın detay sayfasından gelinirse o hayvan seçili olur.
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(int? hayvanId)
    {
        await FormListeleriniDoldur();
        return View(new RandevuFormModel { EvcilHayvanId = hayvanId });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Uye + "," + Roller.Admin)]
    public async Task<IActionResult> Create(RandevuFormModel form)
    {
        if (ModelState.IsValid)
        {
            var sonuc = await servis.OlusturAsync(form);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu talebiniz alındı, onay bekliyor.";
                return RedirectToAction(User.IsInRole(Roller.Admin) ? nameof(Tumu) : nameof(Index));
            }

            ModelState.AddModelError(sonuc.Alan, sonuc.Hata!);
        }

        // Hata varsa formu mesajla birlikte tekrar göster.
        await FormListeleriniDoldur();
        return View(form);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null || !servis.DuzenleyebilirMi(randevu))
        {
            return NotFound();
        }

        await FormListeleriniDoldur();
        return View(new RandevuFormModel
        {
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = DateOnly.FromDateTime(randevu.BaslangicZamani),
            Saat = TimeOnly.FromDateTime(randevu.BaslangicZamani)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RandevuFormModel form)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null || !servis.DuzenleyebilirMi(randevu))
        {
            return NotFound();
        }

        if (ModelState.IsValid)
        {
            var sonuc = await servis.GuncelleAsync(id, form);
            if (sonuc.Basarili)
            {
                TempData["Mesaj"] = "Randevu güncellendi.";
                return RedirectToAction(nameof(Details), new { id });
            }

            ModelState.AddModelError(sonuc.Alan, sonuc.Hata ?? "Randevu bulunamadı.");
        }

        await FormListeleriniDoldur();
        return View(form);
    }

    // İptal onay sayfası.
    public async Task<IActionResult> Iptal(int id)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null || !servis.IptalEdebilirMi(randevu))
        {
            return NotFound();
        }

        return View(randevu);
    }

    [HttpPost, ActionName("Iptal"), ValidateAntiForgeryToken]
    public async Task<IActionResult> IptalOnay(int id)
    {
        var sonuc = await servis.IptalEtAsync(id);
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        // Bu arada durumu değişmişse iptal edilemez, nedeni detay sayfasında gösterilir.
        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Hata ?? "Randevu iptal edildi.";
        return RedirectToAction(nameof(Details), new { id });
    }

    // Hizmet seçilince çağrılır: sadece o hizmeti verenlerin Id değerleri.
    [HttpGet]
    public async Task<IActionResult> Veterinerler(int hizmetId)
    {
        var veterinerler = await servis.HizmetiVerenlerAsync(hizmetId);
        return Json(veterinerler.Select(v => v.Id));
    }

    // Form sayfasındaki JavaScript burayı çağırır, boş saatleri JSON olarak alır.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateOnly tarih, int randevuId = 0)
    {
        return Json(await servis.UygunSaatlerAsync(hizmetId, tarih, randevuId));
    }

    // Formdaki seçim listelerini hazırlar.
    private async Task FormListeleriniDoldur()
    {
        // Admin bütün hayvanları sahibiyle birlikte, üye sadece kendininkileri görür.
        var adminMi = User.IsInRole(Roller.Admin);
        var hayvanlar = adminMi ? await hayvanServisi.TumuAsync() : await hayvanServisi.BenimkilerAsync();
        ViewBag.Hayvanlar = hayvanlar
            .Select(h => new SelectListItem(adminMi ? $"{h.Ad} ({h.Sahip!.AdSoyad})" : h.Ad, h.Id.ToString()))
            .ToList();

        var hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.Hizmetler = hizmetler
            .Select(h => new SelectListItem($"{h.Ad} ({h.SureDakika} dk, {h.Ucret:N2} TL)", h.Id.ToString()))
            .ToList();

        var veterinerler = await db.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();
        ViewBag.Veterinerler = veterinerler
            .Select(v => new SelectListItem($"{v.AdSoyad} ({v.UzmanlikAlanlari})", v.Id.ToString()))
            .ToList();
    }
}
