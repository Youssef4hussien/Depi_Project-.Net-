using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize]
public class DashboardController : Controller
{
    private readonly ISlotService _slotService;

    public DashboardController(ISlotService slotService)
    {
        _slotService = slotService;
    }

    [HttpGet]
    public async Task<IActionResult> Board(int? garageId, int? floorId, SlotStatus? status)
    {
        ViewData["Title"] = "Live board";
        ViewBag.Garages = await _slotService.GetGaragesAsync();
        ViewBag.SelectedGarageId = garageId;
        ViewBag.SelectedFloorId = floorId;
        ViewBag.SelectedStatus = status;

        var slots = await _slotService.GetBoardSlotsAsync(garageId, floorId, status);
        return View(slots);
    }
}