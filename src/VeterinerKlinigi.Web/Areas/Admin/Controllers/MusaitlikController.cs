using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Web.Data;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Veterinerlerin haftalık çalışma saatlerini yönetir.
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class MusaitlikController(
    ApplicationDbContext db,
    ICalismaSaatiService calismaSaatiServisi) : Controller
{
    public async Task<IActionResult> Index()
    {
        var liste = await db.VeterinerMusaitlikleri.Include(m => m.Veteriner).ToListAsync();

        // Veteriner adı, gün (Pazartesi ilk) ve saate göre sırala.
        return View(liste
            .OrderBy(m => m.Veteriner!.AdSoyad)
            .ThenBy(m => m.VeterinerId)
            .ThenBy(m => Array.IndexOf(Gunler.Hepsi, m.Gun))
            .ThenBy(m => m.BaslangicSaati)
            .ToList());
    }

    public async Task<IActionResult> Details(int id)
    {
        var musaitlik = await Bul(id);
        return musaitlik == null ? NotFound() : View(musaitlik);
    }

    // veterinerId: veteriner detay sayfasından gelinirse o veteriner seçili olur.
    public async Task<IActionResult> Create(int veterinerId = 0)
    {
        await FormListeleriniDoldur();
        return View(new VeterinerMusaitlik
        {
            VeterinerId = veterinerId,
            Gun = DayOfWeek.Monday,
            BaslangicSaati = new TimeOnly(9, 0),
            BitisSaati = new TimeOnly(17, 0)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik musaitlik)
    {
        await SaatleriKontrolEt(musaitlik, kayitId: 0);
        if (!ModelState.IsValid)
        {
            await FormListeleriniDoldur();
            return View(musaitlik);
        }

        db.VeterinerMusaitlikleri.Add(musaitlik);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var musaitlik = await Bul(id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        await FormListeleriniDoldur();
        return View(musaitlik);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("Id,VeterinerId,Gun,BaslangicSaati,BitisSaati")] VeterinerMusaitlik form)
    {
        await SaatleriKontrolEt(form, id);
        if (!ModelState.IsValid)
        {
            await FormListeleriniDoldur();
            return View(form);
        }

        var musaitlik = await db.VeterinerMusaitlikleri.FindAsync(id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        musaitlik.VeterinerId = form.VeterinerId;
        musaitlik.Gun = form.Gun;
        musaitlik.BaslangicSaati = form.BaslangicSaati;
        musaitlik.BitisSaati = form.BitisSaati;
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var musaitlik = await Bul(id);
        return musaitlik == null ? NotFound() : View(musaitlik);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var musaitlik = await db.VeterinerMusaitlikleri.FindAsync(id);
        if (musaitlik == null)
        {
            return NotFound();
        }

        db.VeterinerMusaitlikleri.Remove(musaitlik);
        await db.SaveChangesAsync();
        TempData["Mesaj"] = "Müsaitlik silindi.";
        return RedirectToAction(nameof(Index));
    }

    // Kaydı veteriner bilgisiyle birlikte getirir.
    private Task<VeterinerMusaitlik?> Bul(int id)
    {
        return db.VeterinerMusaitlikleri
            .Include(m => m.Veteriner)
            .FirstOrDefaultAsync(m => m.Id == id);
    }

    // Formdaki veteriner ve gün listelerini hazırlar.
    private async Task FormListeleriniDoldur()
    {
        ViewBag.Veterinerler = await db.Veterinerler
            .OrderBy(v => v.AdSoyad)
            .Select(v => new SelectListItem(v.AdSoyad, v.Id.ToString()))
            .ToListAsync();
        ViewBag.GunListesi = Gunler.Hepsi
            .Select(g => new SelectListItem(Gunler.Ad(g), ((int)g).ToString()))
            .ToList();
    }

    // Saat kurallarını kontrol eder ve hataları ModelState'e ekler.
    private async Task SaatleriKontrolEt(VeterinerMusaitlik yeni, int kayitId)
    {
        // Alanlar zaten hatalıysa (boş saat gibi) devam etmeye gerek yok.
        if (!ModelState.IsValid)
        {
            return;
        }

        if (!await db.Veterinerler.AnyAsync(v => v.Id == yeni.VeterinerId))
        {
            ModelState.AddModelError("VeterinerId", "Lütfen bir veteriner seçin.");
            return;
        }

        if (yeni.BitisSaati <= yeni.BaslangicSaati)
        {
            ModelState.AddModelError("BitisSaati", "Bitiş saati başlangıç saatinden sonra olmalıdır.");
            return;
        }

        // Veteriner, klinik kapalıyken müsait olamaz.
        var klinikSaati = await calismaSaatiServisi.GunGetirAsync(yeni.Gun);
        var kapaliNedeni = klinikSaati.KapaliNedeni(yeni.BaslangicSaati, yeni.BitisSaati);
        if (kapaliNedeni != null)
        {
            ModelState.AddModelError(string.Empty, kapaliNedeni);
            return;
        }

        // İki aralık çakışır: her biri, diğeri bitmeden önce başlıyorsa.
        // Düzenlemede kaydın kendisiyle karşılaştırılmaması için Id kontrolü var.
        var cakisiyor = await db.VeterinerMusaitlikleri.AnyAsync(m =>
            m.Id != kayitId
            && m.VeterinerId == yeni.VeterinerId
            && m.Gun == yeni.Gun
            && m.BaslangicSaati < yeni.BitisSaati
            && m.BitisSaati > yeni.BaslangicSaati);
        if (cakisiyor)
        {
            ModelState.AddModelError(string.Empty, "Bu veterinerin aynı gün çakışan bir müsaitlik kaydı var.");
        }
    }
}
