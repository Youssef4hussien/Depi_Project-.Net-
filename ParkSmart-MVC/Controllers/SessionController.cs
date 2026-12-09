using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using ParkSmart_MVC.Hubs;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin,Attendant")]
public class SessionController : Controller
{
    private readonly ISlotService _slotService;
    private readonly IHubContext<ParkingHub> _hubContext;

    public SessionController(ISlotService slotService, IHubContext<ParkingHub> hubContext)
    {
        _slotService = slotService;
        _hubContext = hubContext;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? garageId, string? plateSearch, SlotType? slotType)
    {
        ViewData["Title"] = "Entry & exit";
        ViewBag.Garages = await _slotService.GetGaragesAsync();
        ViewBag.SelectedGarageId = garageId;
        ViewBag.PlateSearch = plateSearch;
        ViewBag.SelectedSlotType = slotType;
        ViewBag.AvailableSlots = await _slotService.GetAvailableSlotsForEntryAsync(garageId, slotType);

        var activeSessions = await _slotService.GetActiveSessionsAsync(garageId, plateSearch);
        return View(activeSessions);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int slotId, string plateNumber, int? garageId, string? plateSearch)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var result = await _slotService.CheckInSlotAsync(slotId, plateNumber, userId);

        if (result.Success && result.Slot != null)
        {
            await _hubContext.Clients.All.SendAsync(
                "SlotUpdated",
                result.Slot.Id,
                result.Slot.Status.ToString(),
                result.Slot.SlotNumber,
                plateNumber.Trim().ToUpperInvariant()
            );
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { garageId, plateSearch });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int slotId, PaymentMethod paymentMethod = PaymentMethod.Cash, int? garageId = null, string? plateSearch = null)
    {
        var result = await _slotService.CheckOutSlotAsync(slotId, paymentMethod);

        if (result.Success && result.Slot != null)
        {
            await _hubContext.Clients.All.SendAsync(
                "SlotUpdated",
                result.Slot.Id,
                result.Slot.Status.ToString(),
                result.Slot.SlotNumber,
                null
            );
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction(nameof(Index), new { garageId, plateSearch });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangeStatus(int slotId, SlotStatus newStatus, int? garageId = null, int? floorId = null)
    {
        var result = await _slotService.ChangeSlotStatusAsync(slotId, newStatus);

        if (result.Success && result.Slot != null)
        {
            await _hubContext.Clients.All.SendAsync(
                "SlotUpdated",
                result.Slot.Id,
                result.Slot.Status.ToString(),
                result.Slot.SlotNumber,
                null
            );
            TempData["SuccessMessage"] = result.Message;
        }
        else
        {
            TempData["ErrorMessage"] = result.Message;
        }

        return RedirectToAction("Board", "Dashboard", new { garageId, floorId });
    }
}