using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Dtos;
using VeterinerKlinigi.Web.Models;
using VeterinerKlinigi.Web.Services;

namespace VeterinerKlinigi.Web.Controllers.Api;

// Raporları sadece admin görebilir (giriş yoksa 401, rol yetersizse 403).
[ApiController]
[Route("api/raporlar")]
[Authorize(Policy = Roller.ApiPolitikasi, Roles = Roller.Admin)]
public class RaporlarApiController(IRaporService servis) : ControllerBase
{
    // GET /api/raporlar/hizmetler?baslangic=2026-12-01&bitis=2026-12-31
    [HttpGet("hizmetler")]
    public async Task<ActionResult<List<HizmetRaporuDto>>> Hizmetler(DateOnly? baslangic, DateOnly? bitis)
    {
        if (bitis < baslangic)
        {
            return Problem("Bitiş tarihi başlangıç tarihinden önce olamaz.", statusCode: StatusCodes.Status400BadRequest);
        }

        return await servis.HizmetRaporuAsync(baslangic, bitis);
    }
}
