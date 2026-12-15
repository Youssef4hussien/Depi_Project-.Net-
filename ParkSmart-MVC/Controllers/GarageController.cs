using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>Garage management for admins: garages, floors, sections and spots.</summary>
[Authorize(Roles = "Admin")]
public class GarageController : Controller
{
    private readonly IGarageAdminService _admin;
    private readonly ISlotService _slots;

    public GarageController(IGarageAdminService admin, ISlotService slots)
    {
        _admin = admin;
        _slots = slots;
    }

    private IActionResult BackToManage(int garageId, Result result, string successMessage)
    {
        if (result.Success) TempData["Success"] = successMessage;
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Manage), new { id = garageId });
    }

    // ---------- Garages ----------

    public async Task<IActionResult> Index() =>
        View(await _admin.GetGaragesAsync());

    [HttpGet]
    public IActionResult Create() => View("Form", new GarageFormViewModel());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GarageFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);

        var result = await _admin.CreateGarageAsync(vm.Name, vm.Address, vm.City);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(vm.Name), result.Error!);
            return View("Form", vm);
        }

        TempData["Success"] = "Garage created with default pricing. Now add floors, sections and spots.";
        return RedirectToAction(nameof(Manage), new { id = result.Value });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var garage = await _admin.GetGarageAsync(id);
        if (garage == null) return NotFound();

        return View("Form", new GarageFormViewModel
        {
            Id = garage.Id,
            Name = garage.Name,
            Address = garage.Address,
            City = garage.City,
            IsActive = garage.IsActive
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(GarageFormViewModel vm)
    {
        if (!ModelState.IsValid) return View("Form", vm);

        var result = await _admin.UpdateGarageAsync(vm.Id, vm.Name, vm.Address, vm.City, vm.IsActive);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(vm.Name), result.Error!);
            return View("Form", vm);
        }

        TempData["Success"] = "Garage updated.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Structure and spots ----------

    public async Task<IActionResult> Manage(int id, int? sectionId, SlotType? type, SlotStatus? status, string? q)
    {
        var structure = await _admin.GetStructureAsync(id);
        if (structure == null) return NotFound();

        return View(new ManageGarageViewModel
        {
            Structure = structure,
            Slots = await _admin.GetSlotsAsync(id, sectionId, type, status, q),
            SectionId = sectionId,
            Type = type,
            Status = status,
            Search = q ?? ""
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddFloor(int garageId, int floorNumber, string name) =>
        BackToManage(garageId, await _admin.AddFloorAsync(garageId, floorNumber, name), "Floor added.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFloor(int id, int garageId) =>
        BackToManage(garageId, await _admin.DeleteFloorAsync(id), "Floor deleted.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSection(int garageId, int floorId, string name) =>
        BackToManage(garageId, await _admin.AddSectionAsync(floorId, name), "Section added.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSection(int id, int garageId) =>
        BackToManage(garageId, await _admin.DeleteSectionAsync(id), "Section deleted.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddSlots(
        int garageId, int sectionId, string prefix, int fromNumber, int toNumber, SlotType type)
    {
        var result = await _admin.AddSlotsAsync(sectionId, prefix, fromNumber, toNumber, type);
        if (result.Success) TempData["Success"] = $"{result.Value} spot(s) added.";
        else TempData["Error"] = result.Error;
        return RedirectToAction(nameof(Manage), new { id = garageId });
    }

    [HttpGet]
    public async Task<IActionResult> EditSlot(int id)
    {
        var slot = await _admin.GetSlotAsync(id);
        if (slot == null) return NotFound();
        return View(slot);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditSlot(int id, string slotNumber, SlotType type)
    {
        var slot = await _admin.GetSlotAsync(id);
        if (slot == null) return NotFound();

        var result = await _admin.UpdateSlotAsync(id, slotNumber, type);
        return BackToManage(slot.GarageId, result, "Spot updated.");
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSlot(int id, int garageId) =>
        BackToManage(garageId, await _admin.DeleteSlotAsync(id), "Spot deleted.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetOutOfService(int id, int garageId) =>
        BackToManage(garageId, await _slots.SetOutOfServiceAsync(id), "Spot is now out of service.");

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ReturnToService(int id, int garageId) =>
        BackToManage(garageId, await _slots.ReturnToServiceAsync(id), "Spot is available again.");
}
