using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public interface IGarageService
{
    Task<List<Garage>> GetAllAsync();
    Task CreateAsync(GarageFormViewModel model);
}