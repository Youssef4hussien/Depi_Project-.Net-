using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Customer")]
public class VehicleController : Controller
{
    private readonly IVehicleService _vehicles;

    public VehicleController(IVehicleService vehicles) => _vehicles = vehicles;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public async Task<IActionResult> Index() =>
        View(await _vehicles.GetUserVehiclesAsync(UserId));

    [HttpGet]
    public IActionResult Create() => View("Form", new VehicleFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VehicleFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);

        var result = await _vehicles.AddAsync(UserId, vm.PlateNumber, vm.Model, vm.Color);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(vm.PlateNumber), result.Error!);
            return View("Form", vm);
        }

        TempData["Success"] = "Vehicle added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var vehicle = await _vehicles.GetAsync(UserId, id);
        if (vehicle == null) return NotFound();

        return View("Form", new VehicleFormViewModel
        {
            Id = vehicle.Id,
            PlateNumber = vehicle.PlateNumber,
            Model = vehicle.Model,
            Color = vehicle.Color
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(VehicleFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);

        var result = await _vehicles.UpdateAsync(UserId, vm.Id, vm.PlateNumber, vm.Model, vm.Color);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(vm.PlateNumber), result.Error!);
            return View("Form", vm);
        }

        TempData["Success"] = "Vehicle updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await _vehicles.DeleteAsync(UserId, id);
        if (result.Success) TempData["Success"] = "Vehicle deleted.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Index));
    }
}
