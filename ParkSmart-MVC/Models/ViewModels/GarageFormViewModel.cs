namespace ParkSmart_MVC.Models.ViewModels;

public class GarageFormViewModel
{
    // Used by Edit only (not a DB change). Create ignores it.
    public int Id { get; set; }

    [Required(ErrorMessage = "Garage name is required.")]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(250)]
    public string? Address { get; set; }

    [MaxLength(100)]
    public string? City { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;
}
