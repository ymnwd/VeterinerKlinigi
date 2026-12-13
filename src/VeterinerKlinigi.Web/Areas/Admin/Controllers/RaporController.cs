using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Web.Models;

namespace VeterinerKlinigi.Web.Areas.Admin.Controllers;

// Rapor sayfası. Veriyi buradan değil, REST API'den alır (js/rapor.js).
[Area("Admin")]
[Authorize(Roles = Roller.Admin)]
public class RaporController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
