using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Randevu kuralları MVC sayfalarıyla aynı serviste (RandevuService) kontrol edilir.
[ApiController]
[Route("api/randevular")]
[Authorize(Policy = Roller.ApiPolitikasi)]
public class RandevularApiController(IRandevuService servis) : ControllerBase
{
    // GET /api/randevular?durum=Bekliyor&veterinerId=1&tarih=2026-12-21
    [HttpGet]
    public async Task<ActionResult<List<RandevuDto>>> Listele([FromQuery] RandevuFiltre filtre)
    {
        var randevular = await servis.ListeleAsync(filtre);
        return randevular.Select(RandevuDto.Olustur).ToList();
    }

    // GET /api/randevular/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RandevuDto>> Getir(int id)
    {
        var randevu = await servis.GetirAsync(id);
        return randevu == null ? NotFound() : RandevuDto.Olustur(randevu);
    }

    // POST /api/randevular
    // Başarılıysa 201 ve yeni kaydın adresi, kurala uymuyorsa 400 ve nedeni döner.
    [HttpPost]
    public async Task<ActionResult<RandevuDto>> Olustur(RandevuFormModel form)
    {
        var sonuc = await servis.OlusturAsync(form);
        if (!sonuc.Basarili)
        {
            return KuralHatasi(sonuc);
        }

        var randevu = await servis.GetirAsync(sonuc.KayitId);
        return CreatedAtAction(nameof(Getir), new { id = sonuc.KayitId }, RandevuDto.Olustur(randevu!));
    }

    // DELETE /api/randevular/5
    // Randevuyu iptal eder. Başarılıysa içerik olmadan 204 döner.
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> IptalEt(int id)
    {
        var sonuc = await servis.IptalEtAsync(id);
        return sonuc.Basarili ? NoContent() : KuralHatasi(sonuc);
    }

    // Kayıt yoksa veya yetki yoksa 404, kural hatasıysa 400.
    private ActionResult KuralHatasi(IslemSonucu sonuc)
    {
        if (!sonuc.Bulundu)
        {
            return NotFound();
        }

        ModelState.AddModelError(sonuc.Alan, sonuc.Hata!);
        return ValidationProblem(ModelState);
    }
}
