using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin")]
public class GarageController : Controller
{
    private readonly IGarageService _garageService;

    public GarageController(IGarageService garageService)
    {
        _garageService = garageService;
    }

    public async Task<IActionResult> Index()
    {
        var garages = await _garageService.GetAllAsync();
        return View(garages);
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
}