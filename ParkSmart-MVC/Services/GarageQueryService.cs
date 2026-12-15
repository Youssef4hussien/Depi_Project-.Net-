using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record GarageListItemDto(int Id, string Name, string? City, string? Address, int TotalSpots, int AvailableSpots);

public record SlotDetailDto(
    int Id, string SlotNumber, SlotType SlotType, SlotStatus Status,
    int GarageId, string GarageName, string FloorName, string SectionName, decimal HourlyRate);

public interface IGarageQueryService
{
    Task<List<GarageListItemDto>> GetGarageListAsync();
    Task<int?> GetFirstActiveGarageIdAsync();
    Task<SlotDetailDto?> GetSlotDetailAsync(int slotId);
}

public class GarageQueryService : IGarageQueryService
{
    private readonly ApplicationDbContext _db;

    public GarageQueryService(ApplicationDbContext db) => _db = db;

    public async Task<List<GarageListItemDto>> GetGarageListAsync()
    {
        var garages = await _db.Garages.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Name)
            .Select(g => new { g.Id, g.Name, g.City, g.Address })
            .ToListAsync();

        var counts = await _db.ParkingSlots.AsNoTracking()
            .GroupBy(s => new { s.Section.Floor.GarageId, s.Status })
            .Select(x => new { x.Key.GarageId, x.Key.Status, Count = x.Count() })
            .ToListAsync();

        return garages.Select(g => new GarageListItemDto(
            g.Id, g.Name, g.City, g.Address,
            counts.Where(c => c.GarageId == g.Id).Sum(c => c.Count),
            counts.Where(c => c.GarageId == g.Id && c.Status == SlotStatus.Available).Sum(c => c.Count)))
            .ToList();
    }

    public async Task<int?> GetFirstActiveGarageIdAsync() =>
        await _db.Garages.AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Id)
            .Select(g => (int?)g.Id)
            .FirstOrDefaultAsync();

    public async Task<SlotDetailDto?> GetSlotDetailAsync(int slotId)
    {
        var slot = await _db.ParkingSlots.AsNoTracking()
            .Where(s => s.Id == slotId)
            .Select(s => new
            {
                s.Id,
                s.SlotNumber,
                s.SlotType,
                s.Status,
                GarageId = s.Section.Floor.GarageId,
                GarageName = s.Section.Floor.Garage.Name,
                FloorName = s.Section.Floor.Name,
                SectionName = s.Section.Name
            })
            .FirstOrDefaultAsync();

        if (slot == null) return null;

        var rate = await _db.PricingRules.AsNoTracking()
            .Where(r => r.GarageId == slot.GarageId && r.SlotType == slot.SlotType)
            .Select(r => r.HourlyRate)
            .FirstOrDefaultAsync();

        return new SlotDetailDto(
            slot.Id, slot.SlotNumber, slot.SlotType, slot.Status,
            slot.GarageId, slot.GarageName, slot.FloorName, slot.SectionName, rate);
    }
}
