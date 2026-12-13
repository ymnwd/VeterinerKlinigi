using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

[ApiController]
[Route("api/hizmetler")]
public class HizmetlerApiController(IVeterinerService servis) : ControllerBase
{
    // GET /api/hizmetler
    [HttpGet]
    public async Task<ActionResult<List<HizmetDto>>> Listele()
    {
        var hizmetler = await servis.HizmetleriListeleAsync();
        return hizmetler.Select(HizmetDto.Olustur).ToList();
    }
}
