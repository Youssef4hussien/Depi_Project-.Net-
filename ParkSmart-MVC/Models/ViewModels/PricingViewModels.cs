namespace ParkSmart_MVC.Models.ViewModels;

public class GarageOption
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class PricingRuleRowViewModel
{
    public int Id { get; set; }
    public SlotType SlotType { get; set; }

    [Range(0, 10000, ErrorMessage = "Hourly rate must be between 0 and 10000.")]
    [Display(Name = "Hourly rate")]
    public decimal HourlyRate { get; set; }

    [Range(0, 240, ErrorMessage = "Grace period must be between 0 and 240 minutes.")]
    [Display(Name = "Grace period (minutes)")]
    public int GraceMinutes { get; set; }

    [Range(0, 10000, ErrorMessage = "Penalty must be between 0 and 10000.")]
    [Display(Name = "Penalty per extra hour")]
    public decimal PenaltyPerHour { get; set; }
}

public class PricingPageViewModel
{
    public int GarageId { get; set; }
    public string? GarageName { get; set; }
    public List<GarageOption> Garages { get; set; } = new();
    public List<PricingRuleRowViewModel> Rules { get; set; } = new();
}
