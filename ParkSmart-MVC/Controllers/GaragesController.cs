using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>Garages as seen by drivers: list and live map.</summary>
[Authorize]
public class GaragesController : Controller
{
    private readonly IGarageQueryService _garages;
    private readonly ISlotService _slots;

    public GaragesController(IGarageQueryService garages, ISlotService slots)
    {
        _garages = garages;
        _slots = slots;
    }

    public async Task<IActionResult> Index() =>
        View(await _garages.GetGarageListAsync());

    public async Task<IActionResult> Map(int id)
    {
        var summary = await _slots.GetSummaryAsync(id);
        if (summary == null) return NotFound();

        var vm = new GarageMapViewModel
        {
            Summary = summary,
            Slots = await _slots.GetGarageSlotsAsync(id),
            CanReserve = User.IsInRole("Customer")
        };
        return View(vm);
    }
}
