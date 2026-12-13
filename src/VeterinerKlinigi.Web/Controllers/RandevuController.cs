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
    // Onaylama, reddetme ve tamamlama yapabilen roller.
    private const string Yoneticiler = Roller.Admin + "," + Roller.Veteriner;

    // Randevularım
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Index()
    {
        return View(await servis.BenimkilerAsync());
    }

    // Yönetim listesi. Admin bütün randevuları, veteriner kendisine alınanları görür.
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Yonetim(RandevuFiltre filtre)
    {
        ViewBag.Filtre = filtre;
        // Rolü olduğu halde veteriner kaydına bağlı değilse sayfada uyarı gösterilir.
        ViewBag.KayitYok = !User.IsInRole(Roller.Admin) && !await servis.VeterinerKaydiVarMiAsync();
        ViewBag.Veterinerler = await db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString()))
            .ToListAsync();
        return View(await servis.YonetilenlerAsync(filtre));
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
        ViewBag.Onaylayabilir = servis.OnaylayabilirMi(randevu);
        ViewBag.MuayeneGirebilir = servis.MuayeneGirebilirMi(randevu);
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
                return RedirectToAction(User.IsInRole(Roller.Admin) ? nameof(Yonetim) : nameof(Index));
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
        return DetayaDon(id, await servis.IptalEtAsync(id), "Randevu iptal edildi.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Onayla(int id)
    {
        return DetayaDon(id, await servis.OnaylaAsync(id), "Randevu onaylandı.");
    }

    // Ret nedeni yazılan sayfa.
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Reddet(int id)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null || !servis.OnaylayabilirMi(randevu))
        {
            return NotFound();
        }

        ViewBag.Randevu = randevu;
        return View(new RedFormModel());
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Reddet(int id, RedFormModel form)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Randevu = await servis.GetirAsync(id);
            return ViewBag.Randevu == null ? NotFound() : View(form);
        }

        return DetayaDon(id, await servis.ReddetAsync(id, form), "Randevu reddedildi.");
    }

    // Randevuyu tamamlama ve muayene notu sayfası.
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Muayene(int id)
    {
        var randevu = await servis.GetirAsync(id);
        if (randevu == null || !servis.MuayeneGirebilirMi(randevu))
        {
            return NotFound();
        }

        ViewBag.Randevu = randevu;
        return View(new MuayeneFormModel { MuayeneNotu = randevu.MuayeneNotu });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Roles = Yoneticiler)]
    public async Task<IActionResult> Muayene(int id, MuayeneFormModel form)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.Randevu = await servis.GetirAsync(id);
            return ViewBag.Randevu == null ? NotFound() : View(form);
        }

        return DetayaDon(id, await servis.MuayeneKaydetAsync(id, form), "Muayene bilgileri kaydedildi.");
    }

    // Kalıcı silme sadece admin içindir. Üye silmez, iptal eder.
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> Delete(int id)
    {
        var randevu = await servis.GetirAsync(id);
        return randevu == null ? NotFound() : View(randevu);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    [Authorize(Roles = Roller.Admin)]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var sonuc = await servis.SilAsync(id);
        if (!sonuc.Basarili)
        {
            return DetayaDon(id, sonuc, "");
        }

        TempData["Mesaj"] = "Randevu silindi.";
        return RedirectToAction(nameof(Yonetim));
    }

    // Yetki yoksa 404. Değilse başarı veya hata mesajıyla detay sayfasına döner.
    private IActionResult DetayaDon(int id, IslemSonucu sonuc, string basariMesaji)
    {
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Hata ?? basariMesaji;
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
