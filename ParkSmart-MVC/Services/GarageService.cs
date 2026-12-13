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

        // Every garage gets one pricing rule per slot type, so fee calculation
        // never fails on a new garage. The admin can edit them in Pricing.
        garage.PricingRules.AddRange(DefaultPricingRules());

        _db.Garages.Add(garage);
        await _db.SaveChangesAsync();
    }

    public async Task<GarageFormViewModel?> GetForEditAsync(int id)
    {
        var garage = await _db.Garages
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);

        if (garage == null)
            return null;

        return new GarageFormViewModel
        {
            Id = garage.Id,
            Name = garage.Name,
            Address = garage.Address,
            City = garage.City,
            IsActive = garage.IsActive
        };
    }

    public async Task<bool> UpdateAsync(int id, GarageFormViewModel model)
    {
        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.Id == id);

        if (garage == null)
            return false;

        garage.Name = model.Name.Trim();
        garage.Address = model.Address?.Trim();
        garage.City = model.City?.Trim();
        garage.IsActive = model.IsActive;

        await _db.SaveChangesAsync();
        return true;
    }

    public async Task<bool?> ToggleActiveAsync(int id)
    {
        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.Id == id);
        if (garage == null)
            return null;

        garage.IsActive = !garage.IsActive;
        await _db.SaveChangesAsync();
        return garage.IsActive;
    }

    public async Task<(bool Success, string? Error)> DeleteAsync(int id)
    {
        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.Id == id);
        if (garage == null)
            return (false, "Garage not found.");

        // Reservations point to slots with Restrict, so any reservation history
        // (active or old) would make the delete fail. Block it with a clear message.
        var hasReservations = await _db.Reservations
            .AnyAsync(r => r.Slot.Section.Floor.GarageId == id);

        if (hasReservations)
            return (false, "This garage has reservations, so it can't be deleted. Deactivate it instead.");

        // Floors, sections, slots and pricing rules are removed by cascade.
        _db.Garages.Remove(garage);
        await _db.SaveChangesAsync();
        return (true, null);
    }

    private static List<PricingRule> DefaultPricingRules() => new()
    {
        new PricingRule { SlotType = SlotType.Regular,  HourlyRate = 20, GraceMinutes = 15, PenaltyPerHour = 10 },
        new PricingRule { SlotType = SlotType.Disabled, HourlyRate = 10, GraceMinutes = 15, PenaltyPerHour = 10 },
        new PricingRule { SlotType = SlotType.Electric, HourlyRate = 30, GraceMinutes = 15, PenaltyPerHour = 15 },
        new PricingRule { SlotType = SlotType.VIP,      HourlyRate = 40, GraceMinutes = 15, PenaltyPerHour = 20 },
    };
}
