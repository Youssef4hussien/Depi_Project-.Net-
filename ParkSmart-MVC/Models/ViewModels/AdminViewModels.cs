using System.ComponentModel.DataAnnotations;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Models.ViewModels;

public class GarageFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Garage name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = "";

    [StringLength(250)]
    public string? Address { get; set; }

    [StringLength(100)]
    public string? City { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}

public class ManageGarageViewModel
{
    public GarageStructureDto Structure { get; set; } = null!;
    public List<AdminSlotDto> Slots { get; set; } = new();
    public int? SectionId { get; set; }
    public SlotType? Type { get; set; }
    public SlotStatus? Status { get; set; }
    public string Search { get; set; } = "";
}

public class PricingRuleRow
{
    public int Id { get; set; }
    public SlotType SlotType { get; set; }

    [Range(0, 10000, ErrorMessage = "Rate must be between 0 and 10000.")]
    [Display(Name = "Hourly rate")]
    public decimal HourlyRate { get; set; }

    [Range(0, 240, ErrorMessage = "Grace period must be between 0 and 240 minutes.")]
    [Display(Name = "Grace (minutes)")]
    public int GraceMinutes { get; set; }

    [Range(0, 10000, ErrorMessage = "Penalty must be between 0 and 10000.")]
    [Display(Name = "Penalty per hour")]
    public decimal PenaltyPerHour { get; set; }
}

public class PricingFormViewModel
{
    public int GarageId { get; set; }
    public string? GarageName { get; set; }
    public List<AdminGarageDto> Garages { get; set; } = new();
    public List<PricingRuleRow> Rules { get; set; } = new();
}

public class ReportsViewModel
{
    public ReportDto Report { get; set; } = null!;
    public List<AdminGarageDto> Garages { get; set; } = new();
}

public record StaffRowDto(string Id, string FullName, string Email, string? Phone, string Role);

public class CreateStaffViewModel
{
    [Required, StringLength(100, MinimumLength = 3)]
    [Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, EmailAddress]
    public string Email { get; set; } = "";

    [Required, Phone]
    [Display(Name = "Phone number")]
    public string PhoneNumber { get; set; } = "";

    [Required, StringLength(100, MinimumLength = 6)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";

    [DataType(DataType.Password)]
    [Display(Name = "Confirm password")]
    [Compare("Password", ErrorMessage = "The password and confirmation do not match.")]
    public string ConfirmPassword { get; set; } = "";
}

public class StaffIndexViewModel
{
    public List<StaffRowDto> Staff { get; set; } = new();
    public CreateStaffViewModel Form { get; set; } = new();
}
