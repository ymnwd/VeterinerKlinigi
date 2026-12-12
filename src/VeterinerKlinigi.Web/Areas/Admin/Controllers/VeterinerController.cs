using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Veterinerleri, verdikleri hizmetleri ve bağlı kullanıcı hesabını yönetir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class VeterinerController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> kullaniciYonetici) : Controller
{
    public async Task<IActionResult> Index()
    {
        // Include: ilişkili hizmetleri de aynı sorguda getirir.
        return View(await db.Veterinerler
            .Include(v => v.Hizmetler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync());
    }

    public async Task<IActionResult> Details(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);
        return veteriner == null ? NotFound() : View(veteriner);
    }

    public async Task<IActionResult> Create()
    {
        await FormListeleriniDoldur([]);
        return View(new Veteriner());
    }

    // secilenHizmetler: formda işaretlenen kutuların Id değerleri.
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("AdSoyad,UzmanlikAlanlari,Telefon,KullaniciId")] Veteriner veteriner,
        int[] secilenHizmetler)
    {
        await HesabiKontrolEt(veteriner.KullaniciId, veterinerId: 0);
        if (!ModelState.IsValid)
        {
            await FormListeleriniDoldur(secilenHizmetler);
            return View(veteriner);
        }

        veteriner.Hizmetler = await db.Hizmetler
            .Where(h => secilenHizmetler.Contains(h.Id)).ToListAsync();
        db.Veterinerler.Add(veteriner);
        await db.SaveChangesAsync();
        await RolleriGuncelle(null, veteriner.KullaniciId);
        TempData["Mesaj"] = "Veteriner eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        await FormListeleriniDoldur(veteriner.Hizmetler.Select(h => h.Id));
        return View(veteriner);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,AdSoyad,UzmanlikAlanlari,Telefon,KullaniciId")] Veteriner form,
        int[] secilenHizmetler)
    {
        await HesabiKontrolEt(form.KullaniciId, id);
        if (!ModelState.IsValid)
        {
            await FormListeleriniDoldur(secilenHizmetler);
            return View(form);
        }

        var veteriner = await db.Veterinerler
            .Include(v => v.Hizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);
        if (veteriner == null)
        {
            return NotFound();
        }

        var eskiKullaniciId = veteriner.KullaniciId;
        veteriner.AdSoyad = form.AdSoyad;
        veteriner.UzmanlikAlanlari = form.UzmanlikAlanlari;
        veteriner.Telefon = form.Telefon;
        veteriner.KullaniciId = form.KullaniciId;
        // Hizmet listesini işaretlenenlerle değiştir; ara tabloyu EF Core günceller.
        veteriner.Hizmetler = await db.Hizmetler
            .Where(h => secilenHizmetler.Contains(h.Id)).ToListAsync();
        await db.SaveChangesAsync();
        await RolleriGuncelle(eskiKullaniciId, veteriner.KullaniciId);
        TempData["Mesaj"] = "Veteriner güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        return veteriner == null ? NotFound() : View(veteriner);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var veteriner = await db.Veterinerler.FindAsync(id);
        if (veteriner == null)
        {
            return NotFound();
        }

        // Randevusu olan veteriner silinemez.
        if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            ModelState.AddModelError(string.Empty, "Bu veterinere ait randevular olduğu için silinemez.");
            return View(veteriner);
        }

        // Müsaitlik saatleri veterinerle birlikte silinir (cascade).
        db.Veterinerler.Remove(veteriner);
        await db.SaveChangesAsync();
        await RolleriGuncelle(veteriner.KullaniciId, null);
        TempData["Mesaj"] = "Veteriner silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Formdaki hizmet kutuları ve kullanıcı listesi için verileri hazırlar.
    private async Task FormListeleriniDoldur(IEnumerable<int> seciliHizmetler)
    {
        ViewBag.Hizmetler = await db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        ViewBag.SeciliHizmetler = seciliHizmetler.ToList();

        // Admin hesapları veteriner olarak seçilemez, listeden çıkarıyoruz.
        var adminler = await kullaniciYonetici.GetUsersInRoleAsync(Roller.Admin);
        var adminIdleri = adminler.Select(a => a.Id).ToList();
        var kullanicilar = await db.Users
            .Where(u => !adminIdleri.Contains(u.Id))
            .OrderBy(u => u.AdSoyad)
            .ToListAsync();
        ViewBag.Kullanicilar = kullanicilar
            .Select(u => new SelectListItem($"{u.AdSoyad} ({u.Email})", u.Id))
            .ToList();
    }

    // Seçilen hesap uygun mu? Hesap seçmek zorunlu değildir.
    private async Task HesabiKontrolEt(string? kullaniciId, int veterinerId)
    {
        if (kullaniciId == null)
        {
            return;
        }

        var kullanici = await kullaniciYonetici.FindByIdAsync(kullaniciId);
        if (kullanici == null || await kullaniciYonetici.IsInRoleAsync(kullanici, Roller.Admin))
        {
            ModelState.AddModelError("KullaniciId", "Bu hesap seçilemez.");
        }
        else if (await db.Veterinerler.AnyAsync(v => v.KullaniciId == kullaniciId && v.Id != veterinerId))
        {
            ModelState.AddModelError("KullaniciId", "Bu hesap başka bir veterinere bağlı.");
        }
    }

    // Bağlı hesap değişince eskisinden Veteriner rolünü alır, yenisine verir.
    private async Task RolleriGuncelle(string? eskiId, string? yeniId)
    {
        if (eskiId == yeniId)
        {
            return;
        }

        var eski = eskiId == null ? null : await kullaniciYonetici.FindByIdAsync(eskiId);
        if (eski != null)
        {
            await kullaniciYonetici.RemoveFromRoleAsync(eski, Roller.Veteriner);
        }

        var yeni = yeniId == null ? null : await kullaniciYonetici.FindByIdAsync(yeniId);
        if (yeni != null && !await kullaniciYonetici.IsInRoleAsync(yeni, Roller.Veteriner))
        {
            await kullaniciYonetici.AddToRoleAsync(yeni, Roller.Veteriner);
        }
    }
}
