using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record AdminGarageDto(int Id, string Name, string? City, string? Address, bool IsActive, int FloorCount, int SpotCount);
public record SectionStructDto(int Id, string Name, int SpotCount);
public record FloorStructDto(int Id, int FloorNumber, string Name, List<SectionStructDto> Sections);
public record GarageStructureDto(int Id, string Name, bool IsActive, List<FloorStructDto> Floors);

public record AdminSlotDto(
    int Id, string SlotNumber, SlotType SlotType, SlotStatus Status,
    int SectionId, string SectionName, string FloorName, int GarageId, decimal HourlyRate);

public record PricingRuleDto(int Id, SlotType SlotType, decimal HourlyRate, int GraceMinutes, decimal PenaltyPerHour);

public interface IGarageAdminService
{
    Task<List<AdminGarageDto>> GetGaragesAsync();
    Task<AdminGarageDto?> GetGarageAsync(int id);
    Task<Result<int>> CreateGarageAsync(string name, string? address, string? city);
    Task<Result> UpdateGarageAsync(int id, string name, string? address, string? city, bool isActive);

    Task<GarageStructureDto?> GetStructureAsync(int garageId);
    Task<Result> AddFloorAsync(int garageId, int floorNumber, string name);
    Task<Result> DeleteFloorAsync(int floorId);
    Task<Result> AddSectionAsync(int floorId, string name);
    Task<Result> DeleteSectionAsync(int sectionId);

    Task<List<AdminSlotDto>> GetSlotsAsync(int garageId, int? sectionId, SlotType? type, SlotStatus? status, string? search);
    Task<AdminSlotDto?> GetSlotAsync(int slotId);
    Task<Result<int>> AddSlotsAsync(int sectionId, string prefix, int fromNumber, int toNumber, SlotType type);
    Task<Result> UpdateSlotAsync(int slotId, string slotNumber, SlotType type);
    Task<Result> DeleteSlotAsync(int slotId);

    Task<List<PricingRuleDto>> GetRulesAsync(int garageId);
    Task<Result> UpdateRulesAsync(int garageId, List<PricingRuleDto> rules);
}

public class GarageAdminService : IGarageAdminService
{
    private readonly ApplicationDbContext _db;

    public GarageAdminService(ApplicationDbContext db) => _db = db;

    private static decimal DefaultRate(SlotType type) => type switch
    {
        SlotType.Regular => 20m,
        SlotType.Disabled => 10m,
        SlotType.Electric => 30m,
        SlotType.VIP => 40m,
        _ => 20m
    };

    // ---------------- Garages ----------------

    public async Task<List<AdminGarageDto>> GetGaragesAsync()
    {
        var garages = await _db.Garages.AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new { g.Id, g.Name, g.City, g.Address, g.IsActive, Floors = g.Floors.Count })
            .ToListAsync();

        var spotCounts = await _db.ParkingSlots.AsNoTracking()
            .GroupBy(s => s.Section.Floor.GarageId)
            .Select(x => new { GarageId = x.Key, Count = x.Count() })
            .ToListAsync();

        return garages.Select(g => new AdminGarageDto(
            g.Id, g.Name, g.City, g.Address, g.IsActive, g.Floors,
            spotCounts.FirstOrDefault(c => c.GarageId == g.Id)?.Count ?? 0)).ToList();
    }

    public async Task<AdminGarageDto?> GetGarageAsync(int id) =>
        (await GetGaragesAsync()).FirstOrDefault(g => g.Id == id);

    public async Task<Result<int>> CreateGarageAsync(string name, string? address, string? city)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return Result<int>.Fail("Garage name is required.");
        if (await _db.Garages.AnyAsync(g => g.Name == name))
            return Result<int>.Fail("A garage with this name already exists.");

        var garage = new Garage
        {
            Name = name,
            Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim(),
            City = string.IsNullOrWhiteSpace(city) ? null : city.Trim(),
            IsActive = true
        };

        // Default pricing so check-out always finds a rule
        foreach (var type in Enum.GetValues<SlotType>())
            garage.PricingRules.Add(new PricingRule
            {
                SlotType = type,
                HourlyRate = DefaultRate(type),
                GraceMinutes = 15,
                PenaltyPerHour = 10m
            });

        _db.Garages.Add(garage);
        await _db.SaveChangesAsync();
        return Result<int>.Ok(garage.Id);
    }

    public async Task<Result> UpdateGarageAsync(int id, string name, string? address, string? city, bool isActive)
    {
        var garage = await _db.Garages.FirstOrDefaultAsync(g => g.Id == id);
        if (garage == null) return Result.Fail("Garage not found.");

        name = (name ?? "").Trim();
        if (name.Length == 0) return Result.Fail("Garage name is required.");
        if (await _db.Garages.AnyAsync(g => g.Name == name && g.Id != id))
            return Result.Fail("A garage with this name already exists.");

        garage.Name = name;
        garage.Address = string.IsNullOrWhiteSpace(address) ? null : address.Trim();
        garage.City = string.IsNullOrWhiteSpace(city) ? null : city.Trim();
        garage.IsActive = isActive;
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    // ---------------- Structure ----------------

    public async Task<GarageStructureDto?> GetStructureAsync(int garageId)
    {
        var garage = await _db.Garages.AsNoTracking()
            .Where(g => g.Id == garageId)
            .Select(g => new { g.Id, g.Name, g.IsActive })
            .FirstOrDefaultAsync();
        if (garage == null) return null;

        var floors = await _db.Floors.AsNoTracking()
            .Where(f => f.GarageId == garageId)
            .OrderBy(f => f.FloorNumber)
            .Select(f => new { f.Id, f.FloorNumber, f.Name })
            .ToListAsync();

        var sections = await _db.Sections.AsNoTracking()
            .Where(s => s.Floor.GarageId == garageId)
            .OrderBy(s => s.Name)
            .Select(s => new { s.Id, s.FloorId, s.Name, SpotCount = s.Slots.Count() })
            .ToListAsync();

        var floorDtos = floors.Select(f => new FloorStructDto(
            f.Id, f.FloorNumber, f.Name,
            sections.Where(s => s.FloorId == f.Id)
                    .Select(s => new SectionStructDto(s.Id, s.Name, s.SpotCount))
                    .ToList())).ToList();

        return new GarageStructureDto(garage.Id, garage.Name, garage.IsActive, floorDtos);
    }

    public async Task<Result> AddFloorAsync(int garageId, int floorNumber, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return Result.Fail("Floor name is required.");
        if (!await _db.Garages.AnyAsync(g => g.Id == garageId)) return Result.Fail("Garage not found.");
        if (await _db.Floors.AnyAsync(f => f.GarageId == garageId && f.FloorNumber == floorNumber))
            return Result.Fail("A floor with this number already exists.");

        _db.Floors.Add(new Floor { GarageId = garageId, FloorNumber = floorNumber, Name = name });
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteFloorAsync(int floorId)
    {
        var floor = await _db.Floors.FirstOrDefaultAsync(f => f.Id == floorId);
        if (floor == null) return Result.Fail("Floor not found.");
        if (await _db.Sections.AnyAsync(s => s.FloorId == floorId))
            return Result.Fail("Remove the sections of this floor first.");

        _db.Floors.Remove(floor);
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> AddSectionAsync(int floorId, string name)
    {
        name = (name ?? "").Trim();
        if (name.Length == 0) return Result.Fail("Section name is required.");
        if (!await _db.Floors.AnyAsync(f => f.Id == floorId)) return Result.Fail("Floor not found.");
        if (await _db.Sections.AnyAsync(s => s.FloorId == floorId && s.Name == name))
            return Result.Fail("This floor already has a section with this name.");

        _db.Sections.Add(new Section { FloorId = floorId, Name = name });
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    public async Task<Result> DeleteSectionAsync(int sectionId)
    {
        var section = await _db.Sections.FirstOrDefaultAsync(s => s.Id == sectionId);
        if (section == null) return Result.Fail("Section not found.");
        if (await _db.ParkingSlots.AnyAsync(s => s.SectionId == sectionId))
            return Result.Fail("Remove the spots of this section first.");

        _db.Sections.Remove(section);
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    // ---------------- Spots ----------------

    public async Task<List<AdminSlotDto>> GetSlotsAsync(
        int garageId, int? sectionId, SlotType? type, SlotStatus? status, string? search)
    {
        var query = _db.ParkingSlots.AsNoTracking()
            .Where(s => s.Section.Floor.GarageId == garageId);

        if (sectionId.HasValue) query = query.Where(s => s.SectionId == sectionId.Value);
        if (type.HasValue) query = query.Where(s => s.SlotType == type.Value);
        if (status.HasValue) query = query.Where(s => s.Status == status.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(s => s.SlotNumber.Contains(term));
        }

        var rows = await query
            .OrderBy(s => s.Section.Floor.FloorNumber).ThenBy(s => s.SlotNumber)
            .Select(s => new
            {
                s.Id, s.SlotNumber, s.SlotType, s.Status, s.SectionId,
                SectionName = s.Section.Name,
                FloorName = s.Section.Floor.Name
            })
            .ToListAsync();

        var rules = await _db.PricingRules.AsNoTracking()
            .Where(r => r.GarageId == garageId)
            .ToListAsync();

        return rows.Select(r => new AdminSlotDto(
            r.Id, r.SlotNumber, r.SlotType, r.Status, r.SectionId, r.SectionName, r.FloorName, garageId,
            rules.FirstOrDefault(x => x.SlotType == r.SlotType)?.HourlyRate ?? 0m)).ToList();
    }

    public async Task<AdminSlotDto?> GetSlotAsync(int slotId)
    {
        var s = await _db.ParkingSlots.AsNoTracking()
            .Where(x => x.Id == slotId)
            .Select(x => new
            {
                x.Id, x.SlotNumber, x.SlotType, x.Status, x.SectionId,
                SectionName = x.Section.Name,
                FloorName = x.Section.Floor.Name,
                GarageId = x.Section.Floor.GarageId
            })
            .FirstOrDefaultAsync();
        if (s == null) return null;

        var rate = await _db.PricingRules.AsNoTracking()
            .Where(r => r.GarageId == s.GarageId && r.SlotType == s.SlotType)
            .Select(r => r.HourlyRate)
            .FirstOrDefaultAsync();

        return new AdminSlotDto(s.Id, s.SlotNumber, s.SlotType, s.Status, s.SectionId, s.SectionName, s.FloorName, s.GarageId, rate);
    }

    public async Task<Result<int>> AddSlotsAsync(int sectionId, string prefix, int fromNumber, int toNumber, SlotType type)
    {
        if (toNumber < fromNumber) return Result<int>.Fail("The end number must be greater than or equal to the start number.");
        if (fromNumber < 0 || toNumber > 9999) return Result<int>.Fail("Numbers must be between 0 and 9999.");
        if (toNumber - fromNumber + 1 > 100) return Result<int>.Fail("You can add at most 100 spots at a time.");
        if (!await _db.Sections.AnyAsync(s => s.Id == sectionId)) return Result<int>.Fail("Section not found.");

        prefix = (prefix ?? "").Trim();
        var names = Enumerable.Range(fromNumber, toNumber - fromNumber + 1)
            .Select(n => prefix + n.ToString("00"))
            .ToList();

        if (names.Any(n => n.Length > 20)) return Result<int>.Fail("The spot number is too long (maximum 20 characters).");

        var existing = await _db.ParkingSlots.AsNoTracking()
            .Where(s => s.SectionId == sectionId && names.Contains(s.SlotNumber))
            .Select(s => s.SlotNumber)
            .ToListAsync();
        if (existing.Count > 0)
            return Result<int>.Fail("These spot numbers already exist: " + string.Join(", ", existing.Take(5)) + ".");

        foreach (var name in names)
            _db.ParkingSlots.Add(new ParkingSlot
            {
                SectionId = sectionId,
                SlotNumber = name,
                SlotType = type,
                Status = SlotStatus.Available
            });

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateException) { return Result<int>.Fail("Could not add the spots. Check for duplicate numbers."); }

        return Result<int>.Ok(names.Count);
    }

    public async Task<Result> UpdateSlotAsync(int slotId, string slotNumber, SlotType type)
    {
        slotNumber = (slotNumber ?? "").Trim();
        if (slotNumber.Length == 0) return Result.Fail("Spot number is required.");
        if (slotNumber.Length > 20) return Result.Fail("The spot number is too long (maximum 20 characters).");

        var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return Result.Fail("Spot not found.");
        if (slot.Status == SlotStatus.Reserved || slot.Status == SlotStatus.Occupied)
            return Result.Fail("A reserved or occupied spot cannot be edited.");

        if (await _db.ParkingSlots.AnyAsync(s => s.SectionId == slot.SectionId && s.SlotNumber == slotNumber && s.Id != slotId))
            return Result.Fail("This section already has a spot with this number.");

        slot.SlotNumber = slotNumber;
        slot.SlotType = type;

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Result.Fail("The spot just changed. Please try again."); }

        return Result.Ok();
    }

    public async Task<Result> DeleteSlotAsync(int slotId)
    {
        var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return Result.Fail("Spot not found.");
        if (slot.Status == SlotStatus.Reserved || slot.Status == SlotStatus.Occupied)
            return Result.Fail("A reserved or occupied spot cannot be deleted.");
        if (await _db.Reservations.AnyAsync(r => r.SlotId == slotId))
            return Result.Fail("This spot has reservation history and cannot be deleted. Mark it out of service instead.");

        _db.ParkingSlots.Remove(slot);
        await _db.SaveChangesAsync();
        return Result.Ok();
    }

    // ---------------- Pricing ----------------

    public async Task<List<PricingRuleDto>> GetRulesAsync(int garageId)
    {
        var rules = await _db.PricingRules.Where(r => r.GarageId == garageId).ToListAsync();

        var added = false;
        foreach (var type in Enum.GetValues<SlotType>())
        {
            if (rules.Any(r => r.SlotType == type)) continue;
            var rule = new PricingRule
            {
                GarageId = garageId,
                SlotType = type,
                HourlyRate = DefaultRate(type),
                GraceMinutes = 15,
                PenaltyPerHour = 10m
            };
            _db.PricingRules.Add(rule);
            rules.Add(rule);
            added = true;
        }
        if (added) await _db.SaveChangesAsync();

        return rules.OrderBy(r => r.SlotType)
            .Select(r => new PricingRuleDto(r.Id, r.SlotType, r.HourlyRate, r.GraceMinutes, r.PenaltyPerHour))
            .ToList();
    }

    public async Task<Result> UpdateRulesAsync(int garageId, List<PricingRuleDto> updates)
    {
        var rules = await _db.PricingRules.Where(r => r.GarageId == garageId).ToListAsync();

        foreach (var u in updates)
        {
            if (u.HourlyRate < 0 || u.HourlyRate > 10000)
                return Result.Fail($"{u.SlotType}: the hourly rate must be between 0 and 10000.");
            if (u.GraceMinutes < 0 || u.GraceMinutes > 240)
                return Result.Fail($"{u.SlotType}: the grace period must be between 0 and 240 minutes.");
            if (u.PenaltyPerHour < 0 || u.PenaltyPerHour > 10000)
                return Result.Fail($"{u.SlotType}: the penalty must be between 0 and 10000.");

            var rule = rules.FirstOrDefault(r => r.Id == u.Id);
            if (rule == null) return Result.Fail("Pricing rule not found.");

            rule.HourlyRate = u.HourlyRate;
            rule.GraceMinutes = u.GraceMinutes;
            rule.PenaltyPerHour = u.PenaltyPerHour;
        }

        await _db.SaveChangesAsync();
        return Result.Ok();
    }
}
