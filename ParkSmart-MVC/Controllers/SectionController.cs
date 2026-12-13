using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

public class SectionController : LayoutControllerBase
{
    public SectionController(IGarageLayoutService layout) : base(layout) { }

    [HttpGet]
    public async Task<IActionResult> Create(int floorId)
    {
        var model = await Layout.GetSectionForCreateAsync(floorId);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SectionFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await Layout.CreateSectionAsync(model);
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
        var model = await Layout.GetSectionForEditAsync(id);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SectionFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View("Form", model);
        }

        var result = await Layout.UpdateSectionAsync(id, model);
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
        var result = await Layout.DeleteSectionAsync(id);
        return Finish(result);
    }
}
