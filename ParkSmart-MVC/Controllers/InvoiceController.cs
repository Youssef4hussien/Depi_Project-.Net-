using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize]
public class InvoiceController : Controller
{
    private readonly IInvoiceService _invoices;

    public InvoiceController(IInvoiceService invoices) => _invoices = invoices;

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    private bool IsStaff => User.IsInRole("Admin") || User.IsInRole("Attendant");

    /// <summary>The signed-in driver's own invoices.</summary>
    [Authorize(Roles = "Customer")]
    public async Task<IActionResult> My() =>
        View(await _invoices.GetUserInvoicesAsync(UserId));

    /// <summary>Drivers see only their own invoices. Staff can open any invoice.</summary>
    public async Task<IActionResult> Details(int id)
    {
        var invoice = await _invoices.GetInvoiceAsync(id, IsStaff ? null : UserId);
        if (invoice == null) return NotFound();
        return View(invoice);
    }
}
