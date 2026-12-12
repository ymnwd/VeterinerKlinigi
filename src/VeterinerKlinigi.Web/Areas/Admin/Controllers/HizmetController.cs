using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Klinik hizmetlerini yönetir. Sadece Admin rolü erişebilir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class HizmetController(ApplicationDbContext db) : Controller
{
    // Liste
    public async Task<IActionResult> Index()
    {
        return View(await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync());
    }

    // Detay: hizmeti veren veterinerleri de getirir.
    public async Task<IActionResult> Details(int id)
    {
        var hizmet = await db.Hizmetler
            .Include(h => h.Veterinerler)
            .FirstOrDefaultAsync(h => h.Id == id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    // Ekleme formunu gösterir.
    public IActionResult Create()
    {
        return View(new Hizmet { SureDakika = 30 });
    }

    // Ekleme formu gönderilince çalışır. Bind: formdan sadece bu alanları kabul et.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind("Ad,Aciklama,SureDakika,Ucret")] Hizmet hizmet)
    {
        // Doğrulama hatası varsa formu hatalarla tekrar göster.
        if (!ModelState.IsValid)
        {
            return View(hizmet);
        }

        db.Hizmetler.Add(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // Düzenleme formunu gösterir.
    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,Aciklama,SureDakika,Ucret")] Hizmet form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        // Kaydı veritabanından bul, formdaki değerleri üzerine yaz.
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        hizmet.Ad = form.Ad;
        hizmet.Aciklama = form.Aciklama;
        hizmet.SureDakika = form.SureDakika;
        hizmet.Ucret = form.Ucret;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // Silmeden önce onay sayfası gösterir.
    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        return hizmet == null ? NotFound() : View(hizmet);
    }

    // Onaydan sonra siler. Adresi yine /Delete olsun diye ActionName kullanılır.
    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var hizmet = await db.Hizmetler.FindAsync(id);
        if (hizmet == null)
        {
            return NotFound();
        }

        // Randevusu olan hizmet silinemez.
        if (await db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            ModelState.AddModelError(string.Empty, "Bu hizmete ait randevular olduğu için silinemez.");
            return View(hizmet);
        }

        db.Hizmetler.Remove(hizmet);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}
