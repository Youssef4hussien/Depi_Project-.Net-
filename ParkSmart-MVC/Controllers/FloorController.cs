using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

public class FloorController : LayoutControllerBase
{
    public FloorController(IGarageLayoutService layout) : base(layout) { }

    [HttpGet]
    public async Task<IActionResult> Create(int garageId)
    {
        var model = await Layout.GetFloorForCreateAsync(garageId);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FloorFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await Layout.CreateFloorAsync(model);
        if (!result.Success)
        {
            if (result.GarageId == null)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        return Finish(result);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await Layout.GetFloorForEditAsync(id);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, FloorFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View("Form", model);
        }

        var result = await Layout.UpdateFloorAsync(id, model);
        if (!result.Success)
        {
            if (result.GarageId == null)
                return NotFound();

            model.Id = id;
            ModelState.AddModelError(string.Empty, result.Error!);
            return View("Form", model);
        }

        return Finish(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Layout.DeleteFloorAsync(id);
        return Finish(result);
    }
}
