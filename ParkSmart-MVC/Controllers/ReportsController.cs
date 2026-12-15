using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkSmart_MVC.Models.ViewModels;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Controllers;

[Authorize(Roles = "Admin")]
public class ReportsController : Controller
{
    private readonly IReportService _reports;
    private readonly IGarageAdminService _admin;

    public ReportsController(IReportService reports, IGarageAdminService admin)
    {
        _reports = reports;
        _admin = admin;
    }

    public async Task<IActionResult> Index(DateTime? start, DateTime? end, int? garageId)
    {
        var toDate = (end ?? DateTime.Now).Date;
        var fromDate = (start ?? toDate.AddDays(-6)).Date;

        // Keep the range reasonable
        if (toDate < fromDate) (fromDate, toDate) = (toDate, fromDate);
        if ((toDate - fromDate).TotalDays > 92) fromDate = toDate.AddDays(-92);

        return View(new ReportsViewModel
        {
            Report = await _reports.GetReportAsync(fromDate, toDate, garageId),
            Garages = await _admin.GetGaragesAsync()
        });
    }
}
