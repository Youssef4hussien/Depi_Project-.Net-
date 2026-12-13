using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

/// <summary>Shared base for the Admin controllers that edit the garage layout.</summary>
[Authorize(Roles = "Admin")]
public abstract class LayoutControllerBase : Controller
{
    protected readonly IGarageLayoutService Layout;

    protected LayoutControllerBase(IGarageLayoutService layout)
    {
        Layout = layout;
    }

    /// <summary>Back to the garage page, or to the garages list if the garage is unknown.</summary>
    protected IActionResult BackToGarage(ServiceResult result)
    {
        return result.GarageId.HasValue
            ? RedirectToAction("Details", "Garage", new { id = result.GarageId.Value })
            : RedirectToAction("Index", "Garage");
    }

    /// <summary>Stores the success or error message, then goes back to the garage page.</summary>
    protected IActionResult Finish(ServiceResult result)
    {
        if (result.Success)
            TempData["Success"] = result.Message ?? "Done.";
        else
            TempData["Error"] = result.Error;

        return BackToGarage(result);
    }
}
