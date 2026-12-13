using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

// Driver side: list of garages and the live garage map.
// (Admin can open it too, to preview what drivers see.)
[Authorize(Roles = "Customer,Admin")]
public class GaragesController : Controller
{
    private readonly IGarageMapService _mapService;

    public GaragesController(IGarageMapService mapService)
    {
        _mapService = mapService;
    }

    public async Task<IActionResult> Index()
    {
        var garages = await _mapService.GetActiveGaragesAsync();
        return View(garages);
    }

    public async Task<IActionResult> Map(int id, SlotType? type)
    {
        var map = await _mapService.GetMapAsync(id, type);
        if (map == null)
            return NotFound();

        return View(map);
    }
}
