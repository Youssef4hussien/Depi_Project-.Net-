using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>Entry and exit gate for attendants.</summary>
[Authorize(Roles = "Attendant,Admin")]
public class SessionController : Controller
{
    private readonly ISessionService _sessions;

    public SessionController(ISessionService sessions) => _sessions = sessions;

    public async Task<IActionResult> Index(string? q)
    {
        var query = (q ?? "").Trim();
        return View(new SessionIndexViewModel
        {
            Query = query,
            Results = await _sessions.SearchAsync(query)
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckIn(int reservationId, string? q)
    {
        var result = await _sessions.CheckInAsync(reservationId);

        if (result.Success) TempData["Success"] = "Vehicle checked in.";
        else TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { q });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> CheckOut(int sessionId, PaymentMethod method, string? q)
    {
        var result = await _sessions.CheckOutAsync(sessionId, method);

        if (!result.Success)
        {
            TempData["Error"] = result.Error;
            return RedirectToAction(nameof(Index), new { q });
        }

        TempData["Success"] = "Vehicle checked out. The invoice is ready.";
        return RedirectToAction("Details", "Invoice", new { id = result.Value });
    }
}
