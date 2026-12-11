using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>
/// TEMPORARY test harness for the backend services (development only).
/// DELETE this controller and Views/Dev before submitting the project.
/// </summary>
[Authorize]
public class DevController : Controller
{
    private readonly IWebHostEnvironment _env;
    private readonly ApplicationDbContext _db;
    private readonly ISlotService _slots;
    private readonly IReservationService _reservations;
    private readonly ISessionService _sessions;

    public DevController(
        IWebHostEnvironment env, ApplicationDbContext db, ISlotService slots,
        IReservationService reservations, ISessionService sessions)
    {
        _env = env;
        _db = db;
        _slots = slots;
        _reservations = reservations;
        _sessions = sessions;
    }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public override void OnActionExecuting(Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        if (!_env.IsDevelopment())
            context.Result = NotFound();
        base.OnActionExecuting(context);
    }

    // /dev/slots?garageId=1
    public async Task<IActionResult> Slots(int garageId = 1) =>
        Json(await _slots.GetGarageSlotsAsync(garageId));

    // /dev/summary?garageId=1
    public async Task<IActionResult> Summary(int garageId = 1) =>
        Json(await _slots.GetSummaryAsync(garageId));

    // /dev/addvehicle?plate=ABC123
    public async Task<IActionResult> AddVehicle(string plate = "ABC123")
    {
        var vehicle = new Vehicle { UserId = UserId, PlateNumber = plate, Model = "Test", Color = "White" };
        _db.Vehicles.Add(vehicle);
        await _db.SaveChangesAsync();
        return Json(new { vehicle.Id, vehicle.PlateNumber });
    }

    // /dev/reserve?slotId=3&vehicleId=1
    public async Task<IActionResult> Reserve(int slotId, int vehicleId)
    {
        var result = await _reservations.ReserveAsync(UserId, slotId, vehicleId);
        return result.Success
            ? Json(new { ok = true, reservationId = result.Value!.Id, expiresAtUtc = result.Value.ExpiresAt })
            : Json(new { ok = false, error = result.Error });
    }

    // /dev/mine
    public async Task<IActionResult> Mine() =>
        Json(await _reservations.GetUserReservationsAsync(UserId));

    // /dev/cancel?id=1
    public async Task<IActionResult> Cancel(int id)
    {
        var result = await _reservations.CancelAsync(UserId, id);
        return Json(new { ok = result.Success, error = result.Error });
    }

    // /dev/search?q=ABC
    public async Task<IActionResult> Search(string q = "") =>
        Json(await _sessions.SearchAsync(q));

    // /dev/checkin?reservationId=1
    public async Task<IActionResult> CheckIn(int reservationId)
    {
        var result = await _sessions.CheckInAsync(reservationId);
        return Json(new { ok = result.Success, sessionId = result.Value, error = result.Error });
    }

    // /dev/checkout?sessionId=1&method=Cash
    public async Task<IActionResult> CheckOut(int sessionId, PaymentMethod method = PaymentMethod.Cash)
    {
        var result = await _sessions.CheckOutAsync(sessionId, method);
        if (!result.Success)
            return Json(new { ok = false, error = result.Error });

        var invoice = await _db.Invoices.AsNoTracking()
            .Where(i => i.Id == result.Value)
            .Select(i => new { i.Id, i.BilledHours, i.Amount, i.Penalty, i.Total, i.PaymentMethod, i.PaidAt })
            .FirstAsync();
        return Json(new { ok = true, invoice });
    }

    // /dev/expire   (runs the expiry job now)
    public async Task<IActionResult> Expire() =>
        Json(new { expired = await _reservations.ExpireDueReservationsAsync() });

    // /dev/outofservice?slotId=5   and   /dev/backinservice?slotId=5
    public async Task<IActionResult> OutOfService(int slotId)
    {
        var r = await _slots.SetOutOfServiceAsync(slotId);
        return Json(new { ok = r.Success, error = r.Error });
    }

    public async Task<IActionResult> BackInService(int slotId)
    {
        var r = await _slots.ReturnToServiceAsync(slotId);
        return Json(new { ok = r.Success, error = r.Error });
    }

    // /dev/live?garageId=1  (shows SignalR events as they arrive)
    public IActionResult Live(int garageId = 1)
    {
        ViewBag.GarageId = garageId;
        return View();
    }
}
