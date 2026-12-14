using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Customer")]
public class ReservationController : Controller
{
    private readonly IReservationService _reservations;

    public ReservationController(IReservationService reservations)
    {
        _reservations = reservations;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    // GET /Reservation/Create?slotId=5
    [HttpGet]
    public async Task<IActionResult> Create(int slotId)
    {
        var vm = await _reservations.GetReserveFormAsync(slotId, UserId);
        return vm == null ? NotFound() : View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ReserveViewModel input)
    {
        if (!ModelState.IsValid)
        {
            var vm = await _reservations.GetReserveFormAsync(input.SlotId, UserId);
            if (vm == null) return NotFound();
            vm.VehicleId = input.VehicleId;
            return View(vm);
        }

        var result = await _reservations.ReserveAsync(UserId, input.SlotId, input.VehicleId!.Value);
        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Create), new { slotId = input.SlotId });
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(My));
    }

    // "My reservations" page with the countdown timers
    [HttpGet]
    public async Task<IActionResult> My()
    {
        var items = await _reservations.GetMyReservationsAsync(UserId);
        return View(items);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _reservations.CancelAsync(UserId, id);
        if (result.Success) TempData["Success"] = result.Message;
        else TempData["Error"] = result.Error;

        return RedirectToAction(nameof(My));
    }
}
