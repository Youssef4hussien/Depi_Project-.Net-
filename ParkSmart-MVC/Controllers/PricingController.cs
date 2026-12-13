using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin")]
public class PricingController : Controller
{
    private readonly IPricingRuleService _pricing;

    public PricingController(IPricingRuleService pricing)
    {
        _pricing = pricing;
    }

    [HttpGet]
    public async Task<IActionResult> Index(int? garageId)
    {
        var garages = await _pricing.GetGarageOptionsAsync();
        if (garages.Count == 0)
            return View(new PricingPageViewModel());

        var selectedId = garageId ?? garages[0].Id;
        var page = await _pricing.GetPageAsync(selectedId);
        if (page == null)
            return NotFound();

        page.Garages = garages;
        return View(page);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(PricingPageViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Garages = await _pricing.GetGarageOptionsAsync();
            return View("Index", model);
        }

        var result = await _pricing.SaveAsync(model);

        if (result.Success)
            TempData["Success"] = result.Message;
        else
            TempData["Error"] = result.Error;

        return RedirectToAction(nameof(Index), new { garageId = model.GarageId });
    }
}
