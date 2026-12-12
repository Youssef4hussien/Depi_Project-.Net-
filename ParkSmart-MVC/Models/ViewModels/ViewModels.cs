using System.ComponentModel.DataAnnotations;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Models.ViewModels;

public class GarageMapViewModel
{
    public GarageSummaryDto Summary { get; set; } = null!;
    public List<SlotDto> Slots { get; set; } = new();
    public bool CanReserve { get; set; }
}

public class VehicleFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Plate number is required.")]
    [StringLength(20)]
    [Display(Name = "Plate number")]
    public string PlateNumber { get; set; } = "";

    [StringLength(50)]
    public string? Model { get; set; }

    [StringLength(30)]
    public string? Color { get; set; }
}

public class ReservationCreateViewModel
{
    public SlotDetailDto Slot { get; set; } = null!;
    public List<VehicleDto> Vehicles { get; set; } = new();
    public int HoldMinutes { get; set; }
}
