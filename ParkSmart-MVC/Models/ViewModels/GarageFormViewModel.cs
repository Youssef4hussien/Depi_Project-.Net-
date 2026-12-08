namespace ParkSmart_MVC.Models.ViewModels;

public class GarageFormViewModel
{
    [Required(ErrorMessage = "Garage name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    public bool IsActive { get; set; } = true;
}