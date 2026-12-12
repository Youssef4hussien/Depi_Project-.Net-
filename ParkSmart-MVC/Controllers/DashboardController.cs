using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>Central live display board (public).</summary>
[AllowAnonymous]
public class DashboardController : Controller
{
    private readonly IGarageQueryService _garages;
    private readonly ISlotService _slots;

    public DashboardController(IGarageQueryService garages, ISlotService slots)
    {
        _garages = garages;
        _slots = slots;
    }

    public async Task<IActionResult> Board(int? id)
    {
        var garageId = id ?? await _garages.GetFirstActiveGarageIdAsync();
        if (garageId == null) return NotFound();

        var summary = await _slots.GetSummaryAsync(garageId.Value);
        if (summary == null) return NotFound();

        return View(new GarageMapViewModel
        {
            Summary = summary,
            Slots = await _slots.GetGarageSlotsAsync(garageId.Value)
        });
    }
}
