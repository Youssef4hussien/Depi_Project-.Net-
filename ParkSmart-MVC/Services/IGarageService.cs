using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public interface IGarageService
{
    Task<List<Garage>> GetAllAsync();
    Task CreateAsync(GarageFormViewModel model);
    Task<GarageFormViewModel?> GetForEditAsync(int id);
    Task<bool> UpdateAsync(int id, GarageFormViewModel model);

    /// <summary>Flips IsActive. Returns the new value, or null if the garage doesn't exist.</summary>
    Task<bool?> ToggleActiveAsync(int id);

    /// <summary>Deletes a garage only if it has no reservation history (FR-GAR-10).</summary>
    Task<(bool Success, string? Error)> DeleteAsync(int id);
}
