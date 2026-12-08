using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public class GarageService : IGarageService
{
    private readonly ApplicationDbContext _db;

    public GarageService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<Garage>> GetAllAsync()
    {
        return await _db.Garages
            .Include(g => g.Floors)
                .ThenInclude(f => f.Sections)
                    .ThenInclude(s => s.Slots)
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .ToListAsync();
    }

    public async Task CreateAsync(GarageFormViewModel model)
    {
        var garage = new Garage
        {
            Name = model.Name.Trim(),
            Address = model.Address?.Trim(),
            City = model.City?.Trim(),
            IsActive = model.IsActive
        };

        _db.Garages.Add(garage);
        await _db.SaveChangesAsync();
    }
}