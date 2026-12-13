using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;
using System.Diagnostics;

namespace ParkSmart_MVC.Controllers;

public class HomeController : Controller
{
    private readonly IGarageQueryService _garages;
    private readonly ISlotService _slots;

    public HomeController(IGarageQueryService garages, ISlotService slots)
    {
        _garages = garages;
        _slots = slots;
    }

    public async Task<IActionResult> Index()
    {
        GarageSummaryDto? summary = null;

        // Signed-in users see the live numbers of the first active garage
        if (User.Identity?.IsAuthenticated == true)
        {
            var garageId = await _garages.GetFirstActiveGarageIdAsync();
            if (garageId.HasValue)
                summary = await _slots.GetSummaryAsync(garageId.Value);
        }

        return View(summary);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}