using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

public class SlotController : LayoutControllerBase
{
    public SlotController(IGarageLayoutService layout) : base(layout) { }

    // ----- Add one spot -----

    [HttpGet]
    public async Task<IActionResult> Create(int sectionId)
    {
        var model = await Layout.GetSlotForCreateAsync(sectionId);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SlotFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View("Form", model);

        var result = await Layout.CreateSlotAsync(model);
        if (!result.Success)
        {
            if (result.GarageId == null)
                return NotFound();

            ModelState.AddModelError(nameof(model.SlotNumber), result.Error!);
            return View("Form", model);
        }

        return Finish(result);
    }

    // ----- Add many spots at once -----

    [HttpGet]
    public async Task<IActionResult> Bulk(int sectionId)
    {
        var model = await Layout.GetBulkForSectionAsync(sectionId);
        if (model == null)
            return NotFound();

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Bulk(BulkSlotsViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await Layout.CreateSlotsBulkAsync(model);
        if (!result.Success)
        {
            if (result.GarageId == null)
                return NotFound();

            ModelState.AddModelError(string.Empty, result.Error!);
            return View(model);
        }

        return Finish(result);
    }

    // ----- Edit -----

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var model = await Layout.GetSlotForEditAsync(id);
        if (model == null)
            return NotFound();

        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, SlotFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            model.Id = id;
            return View("Form", model);
        }

        var result = await Layout.UpdateSlotAsync(id, model);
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

    // ----- Out of service / back in service -----

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleOutOfService(int id)
    {
        var result = await Layout.ToggleOutOfServiceAsync(id);
        return Finish(result);
    }

    // ----- Delete -----

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var result = await Layout.DeleteSlotAsync(id);
        return Finish(result);
    }
}
