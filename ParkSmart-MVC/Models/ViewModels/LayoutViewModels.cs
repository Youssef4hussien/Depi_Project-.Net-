namespace ParkSmart_MVC.Models.ViewModels;

public class FloorFormViewModel
{
    public int Id { get; set; }
    public int GarageId { get; set; }
    public string? GarageName { get; set; }

    [Display(Name = "Floor number")]
    [Range(-5, 100, ErrorMessage = "Floor number must be between -5 and 100.")]
    public int FloorNumber { get; set; }

    [Required(ErrorMessage = "Floor name is required.")]
    [MaxLength(50)]
    [Display(Name = "Floor name")]
    public string Name { get; set; } = string.Empty;
}

public class SectionFormViewModel
{
    public int Id { get; set; }
    public int FloorId { get; set; }
    public string? ContextLabel { get; set; }

    [Required(ErrorMessage = "Section name is required.")]
    [MaxLength(20)]
    [Display(Name = "Section name")]
    public string Name { get; set; } = string.Empty;
}

public class SlotFormViewModel
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public string? ContextLabel { get; set; }
    public SlotStatus CurrentStatus { get; set; } = SlotStatus.Available;

    [Required(ErrorMessage = "Spot number is required.")]
    [MaxLength(20)]
    [Display(Name = "Spot number")]
    public string SlotNumber { get; set; } = string.Empty;

    [Display(Name = "Spot type")]
    public SlotType SlotType { get; set; }
}

public class BulkSlotsViewModel
{
    public int SectionId { get; set; }
    public string? ContextLabel { get; set; }

    [Required(ErrorMessage = "Prefix is required.")]
    [MaxLength(10)]
    [RegularExpression("^[A-Za-z0-9]+$", ErrorMessage = "Use letters and digits only.")]
    public string Prefix { get; set; } = string.Empty;

    [Range(1, 999, ErrorMessage = "Start number must be between 1 and 999.")]
    [Display(Name = "Start number")]
    public int StartNumber { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "You can add 1 to 100 spots at a time.")]
    [Display(Name = "How many spots")]
    public int Count { get; set; } = 10;

    [Display(Name = "Spot type")]
    public SlotType SlotType { get; set; }
}
