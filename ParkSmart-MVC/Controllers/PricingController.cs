using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin")]
public class PricingController : Controller
{
    private readonly IGarageAdminService _admin;

    public PricingController(IGarageAdminService admin) => _admin = admin;

    private async Task<PricingFormViewModel?> BuildAsync(int? garageId)
    {
        var garages = await _admin.GetGaragesAsync();
        var garage = garageId.HasValue
            ? garages.FirstOrDefault(g => g.Id == garageId.Value)
            : garages.FirstOrDefault();
        if (garage == null) return null;

        var rules = await _admin.GetRulesAsync(garage.Id);
        return new PricingFormViewModel
        {
            GarageId = garage.Id,
            GarageName = garage.Name,
            Garages = garages,
            Rules = rules.Select(r => new PricingRuleRow
            {
                Id = r.Id,
                SlotType = r.SlotType,
                HourlyRate = r.HourlyRate,
                GraceMinutes = r.GraceMinutes,
                PenaltyPerHour = r.PenaltyPerHour
            }).ToList()
        };
    }

    public async Task<IActionResult> Index(int? garageId)
    {
        var vm = await BuildAsync(garageId);
        if (vm == null)
        {
            TempData["Error"] = "Create a garage first.";
            return RedirectToAction("Index", "Garage");
        }
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PricingFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            var again = await BuildAsync(form.GarageId);
            if (again == null) return NotFound();
            // Keep what the admin typed, so the errors make sense
            again.Rules = form.Rules;
            return View(again);
        }

        var updates = form.Rules
            .Select(r => new PricingRuleDto(r.Id, r.SlotType, r.HourlyRate, r.GraceMinutes, r.PenaltyPerHour))
            .ToList();

        var result = await _admin.UpdateRulesAsync(form.GarageId, updates);
        if (result.Success) TempData["Success"] = "Pricing saved.";
        else TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { garageId = form.GarageId });
    }
}
