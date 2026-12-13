using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Üye sadece kendi hayvanlarını görür. Kural EvcilHayvanService içindedir.
[ApiController]
[Route("api/hayvanlar")]
[Authorize(Policy = Roller.ApiPolitikasi)]
public class HayvanlarApiController(IEvcilHayvanService servis) : ControllerBase
{
    // GET /api/hayvanlar
    [HttpGet]
    public async Task<ActionResult<List<HayvanDto>>> Listele()
    {
        var hayvanlar = await servis.TumuAsync();
        return hayvanlar.Select(HayvanDto.Olustur).ToList();
    }

    // GET /api/hayvanlar/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<HayvanDto>> Getir(int id)
    {
        var hayvan = await servis.GetirAsync(id);
        return hayvan == null ? NotFound() : HayvanDto.Olustur(hayvan);
    }

    // GET /api/hayvanlar/5/asilar
    // Aşı geçmişi ve yaklaşan aşılar. Hayvan başkasına aitse 404.
    [HttpGet("{id:int}/asilar")]
    public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
    {
        var hayvan = await servis.GetirAsync(id);
        return hayvan == null ? NotFound() : AsiTakvimiDto.Olustur(hayvan);
    }
}
