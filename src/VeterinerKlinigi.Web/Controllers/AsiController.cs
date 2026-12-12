using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers;

// Bir hayvana ait aşı kayıtları. Liste, hayvanın detay sayfasında gösterilir.
[Authorize]
public class AsiController(
    IAsiKaydiService servis,
    IEvcilHayvanService hayvanServisi) : Controller
{
    // Yaklaşan Aşılar: üyenin bütün hayvanlarının sonraki dozları.
    [Authorize(Roles = Roller.Uye)]
    public async Task<IActionResult> Yaklasan()
    {
        return View(await servis.YaklasanlarAsync());
    }

    // hayvanId: aşının ekleneceği hayvan.
    public async Task<IActionResult> Create(int hayvanId)
    {
        var hayvan = await hayvanServisi.GetirAsync(hayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        return View(new AsiKaydi
        {
            EvcilHayvanId = hayvanId,
            YapildigiTarih = DateOnly.FromDateTime(DateTime.Today)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [Bind("EvcilHayvanId,AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi kayit)
    {
        // Hayvan başkasına aitse burada 404 dönülür.
        var hayvan = await hayvanServisi.GetirAsync(kayit.EvcilHayvanId);
        if (hayvan == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = hayvan.Ad;
        if (!ModelState.IsValid)
        {
            return View(kayit);
        }

        var sonuc = await servis.EkleAsync(kayit);
        if (!sonuc.Basarili)
        {
            return HataGoster(sonuc, kayit);
        }

        TempData["Mesaj"] = "Aşı kaydı eklendi.";
        return HayvanaDon(kayit.EvcilHayvanId);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await servis.GetirAsync(id);
        if (kayit == null)
        {
            return NotFound();
        }

        ViewBag.HayvanAdi = kayit.EvcilHayvan!.Ad;
        return View(kayit);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(
        int id,
        [Bind("AsiAdi,YapildigiTarih,SonrakiDozTarihi")] AsiKaydi form)
    {
        var kayit = await servis.GetirAsync(id);
        if (kayit == null)
        {
            return NotFound();
        }

        // Hayvan bilgisi formdan değil, veritabanındaki kayıttan alınır.
        form.EvcilHayvanId = kayit.EvcilHayvanId;
        ViewBag.HayvanAdi = kayit.EvcilHayvan!.Ad;
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var sonuc = await servis.GuncelleAsync(id, form);
        if (!sonuc.Basarili)
        {
            return HataGoster(sonuc, form);
        }

        TempData["Mesaj"] = "Aşı kaydı güncellendi.";
        return HayvanaDon(kayit.EvcilHayvanId);
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await servis.GetirAsync(id);
        return kayit == null ? NotFound() : View(kayit);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteOnay(int id)
    {
        var kayit = await servis.GetirAsync(id);
        if (kayit == null)
        {
            return NotFound();
        }

        await servis.SilAsync(id);
        TempData["Mesaj"] = "Aşı kaydı silindi.";
        return HayvanaDon(kayit.EvcilHayvanId);
    }

    // İşlemden sonra hayvanın detay sayfasına döner.
    private IActionResult HayvanaDon(int hayvanId)
    {
        return RedirectToAction("Details", "Hayvan", new { id = hayvanId });
    }

    private IActionResult HataGoster(IslemSonucu sonuc, AsiKaydi model)
    {
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        ModelState.AddModelError(sonuc.Alan, sonuc.Hata!);
        return View(model);
    }
}
