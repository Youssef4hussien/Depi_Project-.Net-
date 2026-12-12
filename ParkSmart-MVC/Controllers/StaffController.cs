using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Controllers;

/// <summary>Admins create and remove attendant accounts.</summary>
[Authorize(Roles = "Admin")]
public class StaffController : Controller
{
    private readonly UserManager<ApplicationUser> _users;

    public StaffController(UserManager<ApplicationUser> users) => _users = users;

    private async Task<List<StaffRowDto>> LoadStaffAsync()
    {
        var rows = new List<StaffRowDto>();
        foreach (var role in new[] { "Admin", "Attendant" })
        {
            var members = await _users.GetUsersInRoleAsync(role);
            rows.AddRange(members.Select(u => new StaffRowDto(
                u.Id, u.FullName, u.Email ?? "", u.PhoneNumber, role)));
        }
        return rows.OrderBy(r => r.Role).ThenBy(r => r.FullName).ToList();
    }

    public async Task<IActionResult> Index() =>
        View(new StaffIndexViewModel { Staff = await LoadStaffAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "Form")] CreateStaffViewModel form)
    {
        if (!ModelState.IsValid)
            return View("Index", new StaffIndexViewModel { Staff = await LoadStaffAsync(), Form = form });

        var user = new ApplicationUser
        {
            UserName = form.Email,
            Email = form.Email,
            PhoneNumber = form.PhoneNumber,
            FullName = form.FullName.Trim(),
            EmailConfirmed = true
        };

        var result = await _users.CreateAsync(user, form.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View("Index", new StaffIndexViewModel { Staff = await LoadStaffAsync(), Form = form });
        }

        await _users.AddToRoleAsync(user, "Attendant");
        TempData["Success"] = "Attendant account created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == User.FindFirstValue(ClaimTypes.NameIdentifier))
        {
            TempData["Error"] = "You cannot delete your own account.";
            return RedirectToAction(nameof(Index));
        }

        var user = await _users.FindByIdAsync(id);
        if (user == null || !await _users.IsInRoleAsync(user, "Attendant"))
        {
            TempData["Error"] = "Only attendant accounts can be deleted here.";
            return RedirectToAction(nameof(Index));
        }

        var result = await _users.DeleteAsync(user);
        if (result.Succeeded) TempData["Success"] = "Attendant account deleted.";
        else TempData["Error"] = "Could not delete this account.";
        return RedirectToAction(nameof(Index));
    }
}
