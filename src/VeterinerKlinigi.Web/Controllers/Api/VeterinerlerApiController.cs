using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Veteriner bilgileri herkese açıktır, giriş gerekmez.
[ApiController]
[Route("api/veterinerler")]
public class VeterinerlerApiController(
    IVeterinerService servis,
    IRandevuService randevuServisi) : ControllerBase
{
    // GET /api/veterinerler?uzmanlik=cerrahi&hizmetId=1
    [HttpGet]
    public async Task<ActionResult<List<VeterinerDto>>> Listele(string? uzmanlik, int? hizmetId)
    {
        var veterinerler = await servis.ListeleAsync(uzmanlik, hizmetId);
        return veterinerler.Select(VeterinerDto.Olustur).ToList();
    }

    // GET /api/veterinerler/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<VeterinerDto>> Getir(int id)
    {
        var veteriner = await servis.GetirAsync(id);
        return veteriner == null ? NotFound() : VeterinerDto.Olustur(veteriner);
    }

    // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
    // Seçilen tarihte, seçilen hizmet için uygun hekimler ve boş saatleri.
    [HttpGet("uygun")]
    public async Task<ActionResult<List<UygunSaat>>> Uygun(int? hizmetId, DateOnly? tarih)
    {
        if (hizmetId == null || tarih == null)
        {
            return Problem("hizmetId ve tarih zorunludur.", statusCode: StatusCodes.Status400BadRequest);
        }

        if (!await servis.HizmetVarMiAsync(hizmetId.Value))
        {
            return Problem("Hizmet bulunamadı.", statusCode: StatusCodes.Status404NotFound);
        }

        return await randevuServisi.UygunSaatlerAsync(hizmetId.Value, tarih.Value);
    }
}
