using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin")]
public class GarageController : Controller
{
    private readonly IGarageService _garageService;
    private readonly IGarageLayoutService _layoutService;

    public GarageController(IGarageService garageService, IGarageLayoutService layoutService)
    {
        _garageService = garageService;
        _layoutService = layoutService;
    }

    public async Task<IActionResult> Index()
    {
        var garages = await _garageService.GetAllAsync();
        return View(garages);
    }

    // Management page: floors > sections > spots of one garage
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var garage = await _layoutService.GetGarageWithLayoutAsync(id);
        if (garage == null)
            return NotFound();

        return View(garage);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new GarageFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(GarageFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        await _garageService.CreateAsync(model);

        TempData["Success"] = $"Garage \"{model.Name}\" was added.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await _garageService.GetForEditAsync(id);
        if (model == null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, GarageFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View(model);
        }

        var updated = await _garageService.UpdateAsync(id, model);
        if (!updated)
            return NotFound();

        TempData["Success"] = $"Garage \"{model.Name}\" was updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        var isActive = await _garageService.ToggleActiveAsync(id);
        if (isActive == null)
            return NotFound();

        TempData["Success"] = isActive.Value ? "Garage activated." : "Garage deactivated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, error) = await _garageService.DeleteAsync(id);

        if (success)
            TempData["Success"] = "Garage deleted.";
        else
            TempData["Error"] = error;

        return RedirectToAction(nameof(Index));
    }
}
