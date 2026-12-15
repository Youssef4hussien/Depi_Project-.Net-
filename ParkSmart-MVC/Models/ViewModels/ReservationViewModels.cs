using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ParkSmart_MVC.Models.ViewModels;

/// <summary>Data for the "Reserve a spot" page.</summary>
public class ReserveViewModel
{
    public int SlotId { get; set; }
    public string GarageName { get; set; } = "";
    public string SlotNumber { get; set; } = "";
    public SlotType SlotType { get; set; }
    public SlotStatus SlotStatus { get; set; }
    public int HoldMinutes { get; set; }

    [Required(ErrorMessage = "Please choose a vehicle.")]
    [Display(Name = "Vehicle")]
    public int? VehicleId { get; set; }

    public List<SelectListItem> Vehicles { get; set; } = new();
}

/// <summary>One row in "My reservations".</summary>
public class ReservationItemViewModel
{
    public int Id { get; set; }
    public string GarageName { get; set; } = "";
    public string SlotNumber { get; set; } = "";
    public string PlateNumber { get; set; } = "";
    public ReservationStatus Status { get; set; }
    public DateTime ReservedAtUtc { get; set; }

    /// <summary>ExpiresAt as UTC ISO-8601 with a trailing Z, so JavaScript reads it as UTC.</summary>
    public string ExpiresAtIso { get; set; } = "";
}
