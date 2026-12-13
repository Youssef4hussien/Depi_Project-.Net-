using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public interface IGarageMapService
{
    /// <summary>Active garages with their total and available spot counts (driver list).</summary>
    Task<List<GarageCardViewModel>> GetActiveGaragesAsync();

    /// <summary>Floors, sections and spots of one active garage. Null if missing or inactive.</summary>
    Task<GarageMapViewModel?> GetMapAsync(int garageId, SlotType? typeFilter);
}
