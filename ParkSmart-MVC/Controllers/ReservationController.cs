
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Customer")]
public class ReservationController : Controller
{
    private readonly IReservationService _reservations;
    private readonly IVehicleService _vehicles;
    private readonly IGarageQueryService _garages;
    private readonly ReservationOptions _options;

    public ReservationController(
        IReservationService reservations,
        IVehicleService vehicles,
        IGarageQueryService garages,
        IOptions<ReservationOptions> options)
    {
        _reservations = reservations;
        _vehicles = vehicles;
        _garages = garages;
        _options = options.Value;
    }

    private string UserId =>
        User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    [HttpGet]
    public async Task<IActionResult> Create(int slotId)
    {
        var slot = await _garages.GetSlotDetailAsync(slotId);

        if (slot == null)
            return NotFound();

        if (slot.Status != SlotStatus.Available)
        {
            TempData["Error"] = "This spot is not available.";
            return RedirectToAction("Map", "Garages", new { id = slot.GarageId });
        }

        var vehicles = await _vehicles.GetUserVehiclesAsync(UserId);

        if (vehicles.Count == 0)
        {
            TempData["Error"] = "Add a vehicle first, then reserve your spot.";
            return RedirectToAction("Create", "Vehicle");
        }

        return View(new ReservationCreateViewModel
        {
            Slot = slot,
            Vehicles = vehicles,
            HoldMinutes = _options.HoldMinutes
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(int slotId, int vehicleId)
    {
        var result = await _reservations.ReserveAsync(UserId, slotId, vehicleId);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;

            var slot = await _garages.GetSlotDetailAsync(slotId);

            return slot == null
                ? RedirectToAction("Index", "Garages")
                : RedirectToAction("Map", "Garages", new { id = slot.GarageId });
        }

        TempData["Success"] = "Spot reserved. Arrive before the timer runs out.";
        return RedirectToAction(nameof(My));
    }

    [HttpGet]
    public async Task<IActionResult> My()
    {
        return View(await _reservations.GetUserReservationsAsync(UserId));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _reservations.CancelAsync(UserId, id);

        if (result.Success)
            TempData["Success"] = "Reservation cancelled.";
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(My));
    }
}
