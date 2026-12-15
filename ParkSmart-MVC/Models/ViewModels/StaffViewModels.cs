using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Models.ViewModels;

public class SessionIndexViewModel
{
    public string Query { get; set; } = "";
    public List<ReservationLookupDto> Results { get; set; } = new();
}
