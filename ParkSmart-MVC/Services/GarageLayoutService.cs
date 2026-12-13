using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public class GarageLayoutService : IGarageLayoutService
{
    private readonly ApplicationDbContext _db;

    public GarageLayoutService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<Garage?> GetGarageWithLayoutAsync(int garageId)
    {
        return await _db.Garages
            .Include(g => g.Floors)
                .ThenInclude(f => f.Sections)
                    .ThenInclude(s => s.Slots)
            .AsSplitQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == garageId);
    }

    // ------------------------------------------------------------------
    // Floors
    // ------------------------------------------------------------------

    public async Task<FloorFormViewModel?> GetFloorForCreateAsync(int garageId)
    {
        var garage = await _db.Garages.AsNoTracking().FirstOrDefaultAsync(g => g.Id == garageId);
        if (garage == null)
            return null;

        // Suggest the next floor number (0 for the first floor)
        var max = await _db.Floors
            .Where(f => f.GarageId == garageId)
            .MaxAsync(f => (int?)f.FloorNumber);
        var next = max.HasValue ? max.Value + 1 : 0;

        return new FloorFormViewModel
        {
            GarageId = garageId,
            GarageName = garage.Name,
            FloorNumber = next,
            Name = next == 0 ? "Ground floor" : $"Floor {next}"
        };
    }

    public async Task<FloorFormViewModel?> GetFloorForEditAsync(int floorId)
    {
        var floor = await _db.Floors
            .AsNoTracking()
            .Include(f => f.Garage)
            .FirstOrDefaultAsync(f => f.Id == floorId);

        if (floor == null)
            return null;

        return new FloorFormViewModel
        {
            Id = floor.Id,
            GarageId = floor.GarageId,
            GarageName = floor.Garage.Name,
            FloorNumber = floor.FloorNumber,
            Name = floor.Name
        };
    }

    public async Task<ServiceResult> CreateFloorAsync(FloorFormViewModel model)
    {
        if (!await _db.Garages.AnyAsync(g => g.Id == model.GarageId))
            return ServiceResult.Fail("Garage not found.");

        var duplicate = await _db.Floors.AnyAsync(f =>
            f.GarageId == model.GarageId && f.FloorNumber == model.FloorNumber);
        if (duplicate)
            return ServiceResult.Fail($"Floor number {model.FloorNumber} already exists in this garage.", model.GarageId);

        var name = model.Name.Trim();
        _db.Floors.Add(new Floor
        {
            GarageId = model.GarageId,
            FloorNumber = model.FloorNumber,
            Name = name
        });
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(model.GarageId, $"Floor \"{name}\" was added.");
    }

    public async Task<ServiceResult> UpdateFloorAsync(int floorId, FloorFormViewModel model)
    {
        var floor = await _db.Floors.FirstOrDefaultAsync(f => f.Id == floorId);
        if (floor == null)
            return ServiceResult.Fail("Floor not found.");

        var duplicate = await _db.Floors.AnyAsync(f =>
            f.GarageId == floor.GarageId && f.Id != floorId && f.FloorNumber == model.FloorNumber);
        if (duplicate)
            return ServiceResult.Fail($"Floor number {model.FloorNumber} already exists in this garage.", floor.GarageId);

        floor.FloorNumber = model.FloorNumber;
        floor.Name = model.Name.Trim();
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(floor.GarageId, $"Floor \"{floor.Name}\" was updated.");
    }

    public async Task<ServiceResult> DeleteFloorAsync(int floorId)
    {
        var floor = await _db.Floors.FirstOrDefaultAsync(f => f.Id == floorId);
        if (floor == null)
            return ServiceResult.Fail("Floor not found.");

        // Reservations point to spots with Restrict, so history blocks the delete.
        var hasReservations = await _db.Reservations.AnyAsync(r => r.Slot.Section.FloorId == floorId);
        if (hasReservations)
            return ServiceResult.Fail(
                "This floor has reservation history, so it can't be deleted. Take its spots out of service instead.",
                floor.GarageId);

        // Sections and spots are removed by cascade.
        _db.Floors.Remove(floor);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(floor.GarageId, "Floor deleted.");
    }

    // ------------------------------------------------------------------
    // Sections
    // ------------------------------------------------------------------

    public async Task<SectionFormViewModel?> GetSectionForCreateAsync(int floorId)
    {
        var floor = await _db.Floors
            .AsNoTracking()
            .Include(f => f.Garage)
            .Include(f => f.Sections)
            .FirstOrDefaultAsync(f => f.Id == floorId);

        if (floor == null)
            return null;

        // Suggest the next letter: A, B, C ...
        var count = floor.Sections.Count;
        var suggestion = count < 26 ? ((char)('A' + count)).ToString() : string.Empty;

        return new SectionFormViewModel
        {
            FloorId = floorId,
            ContextLabel = $"{floor.Garage.Name} · {floor.Name}",
            Name = suggestion
        };
    }

    public async Task<SectionFormViewModel?> GetSectionForEditAsync(int sectionId)
    {
        var section = await LoadSectionAsync(sectionId);
        if (section == null)
            return null;

        return new SectionFormViewModel
        {
            Id = section.Id,
            FloorId = section.FloorId,
            ContextLabel = $"{section.Floor.Garage.Name} · {section.Floor.Name}",
            Name = section.Name
        };
    }

    public async Task<ServiceResult> CreateSectionAsync(SectionFormViewModel model)
    {
        var floor = await _db.Floors.AsNoTracking().FirstOrDefaultAsync(f => f.Id == model.FloorId);
        if (floor == null)
            return ServiceResult.Fail("Floor not found.");

        var name = model.Name.Trim();
        var duplicate = await _db.Sections.AnyAsync(s => s.FloorId == model.FloorId && s.Name == name);
        if (duplicate)
            return ServiceResult.Fail($"Section \"{name}\" already exists on this floor.", floor.GarageId);

        _db.Sections.Add(new Section { FloorId = model.FloorId, Name = name });
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(floor.GarageId, $"Section \"{name}\" was added.");
    }

    public async Task<ServiceResult> UpdateSectionAsync(int sectionId, SectionFormViewModel model)
    {
        var section = await _db.Sections
            .Include(s => s.Floor)
            .FirstOrDefaultAsync(s => s.Id == sectionId);
        if (section == null)
            return ServiceResult.Fail("Section not found.");

        var garageId = section.Floor.GarageId;
        var name = model.Name.Trim();

        var duplicate = await _db.Sections.AnyAsync(s =>
            s.FloorId == section.FloorId && s.Id != sectionId && s.Name == name);
        if (duplicate)
            return ServiceResult.Fail($"Section \"{name}\" already exists on this floor.", garageId);

        section.Name = name;
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(garageId, $"Section \"{name}\" was updated.");
    }

    public async Task<ServiceResult> DeleteSectionAsync(int sectionId)
    {
        var section = await _db.Sections
            .Include(s => s.Floor)
            .FirstOrDefaultAsync(s => s.Id == sectionId);
        if (section == null)
            return ServiceResult.Fail("Section not found.");

        var garageId = section.Floor.GarageId;

        var hasReservations = await _db.Reservations.AnyAsync(r => r.Slot.SectionId == sectionId);
        if (hasReservations)
            return ServiceResult.Fail(
                "This section has reservation history, so it can't be deleted. Take its spots out of service instead.",
                garageId);

        _db.Sections.Remove(section);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(garageId, "Section deleted.");
    }

    // ------------------------------------------------------------------
    // Spots
    // ------------------------------------------------------------------

    public async Task<SlotFormViewModel?> GetSlotForCreateAsync(int sectionId)
    {
        var section = await LoadSectionAsync(sectionId);
        if (section == null)
            return null;

        return new SlotFormViewModel
        {
            SectionId = sectionId,
            ContextLabel = SectionLabel(section),
            SlotType = SlotType.Regular
        };
    }

    public async Task<SlotFormViewModel?> GetSlotForEditAsync(int slotId)
    {
        var slot = await _db.ParkingSlots
            .AsNoTracking()
            .Include(s => s.Section).ThenInclude(sec => sec.Floor).ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == slotId);

        if (slot == null)
            return null;

        return new SlotFormViewModel
        {
            Id = slot.Id,
            SectionId = slot.SectionId,
            ContextLabel = SectionLabel(slot.Section),
            SlotNumber = slot.SlotNumber,
            SlotType = slot.SlotType,
            CurrentStatus = slot.Status
        };
    }

    public async Task<BulkSlotsViewModel?> GetBulkForSectionAsync(int sectionId)
    {
        var section = await LoadSectionAsync(sectionId);
        if (section == null)
            return null;

        var existingCount = await _db.ParkingSlots.CountAsync(s => s.SectionId == sectionId);

        return new BulkSlotsViewModel
        {
            SectionId = sectionId,
            ContextLabel = SectionLabel(section),
            Prefix = section.Name.Trim().ToUpperInvariant(),
            StartNumber = existingCount + 1,
            Count = 10,
            SlotType = SlotType.Regular
        };
    }

    public async Task<ServiceResult> CreateSlotAsync(SlotFormViewModel model)
    {
        var section = await LoadSectionAsync(model.SectionId);
        if (section == null)
            return ServiceResult.Fail("Section not found.");

        var garageId = section.Floor.GarageId;
        var number = model.SlotNumber.Trim();

        var duplicate = await _db.ParkingSlots.AnyAsync(s =>
            s.SectionId == model.SectionId && s.SlotNumber == number);
        if (duplicate)
            return ServiceResult.Fail($"Spot number \"{number}\" already exists in this section.", garageId);

        _db.ParkingSlots.Add(new ParkingSlot
        {
            SectionId = model.SectionId,
            SlotNumber = number,
            SlotType = model.SlotType,
            Status = SlotStatus.Available
        });
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(garageId, $"Spot {number} was added.");
    }

    public async Task<ServiceResult> CreateSlotsBulkAsync(BulkSlotsViewModel model)
    {
        var section = await LoadSectionAsync(model.SectionId);
        if (section == null)
            return ServiceResult.Fail("Section not found.");

        var garageId = section.Floor.GarageId;
        var prefix = model.Prefix.Trim().ToUpperInvariant();

        var wanted = Enumerable.Range(model.StartNumber, model.Count)
            .Select(n => $"{prefix}-{n:D2}")
            .ToList();

        var existing = await _db.ParkingSlots
            .Where(s => s.SectionId == model.SectionId)
            .Select(s => s.SlotNumber)
            .ToListAsync();
        var existingSet = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var toCreate = wanted.Where(n => !existingSet.Contains(n)).ToList();
        if (toCreate.Count == 0)
            return ServiceResult.Fail("All of these spot numbers already exist in this section.", garageId);

        foreach (var number in toCreate)
        {
            _db.ParkingSlots.Add(new ParkingSlot
            {
                SectionId = model.SectionId,
                SlotNumber = number,
                SlotType = model.SlotType,
                Status = SlotStatus.Available
            });
        }
        await _db.SaveChangesAsync();

        var skipped = wanted.Count - toCreate.Count;
        var message = skipped == 0
            ? $"Created {toCreate.Count} spots ({toCreate.First()} to {toCreate.Last()})."
            : $"Created {toCreate.Count} spots. {skipped} already existed and were skipped.";

        return ServiceResult.Ok(garageId, message);
    }

    public async Task<ServiceResult> UpdateSlotAsync(int slotId, SlotFormViewModel model)
    {
        var slot = await _db.ParkingSlots
            .Include(s => s.Section).ThenInclude(sec => sec.Floor)
            .FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null)
            return ServiceResult.Fail("Spot not found.");

        var garageId = slot.Section.Floor.GarageId;

        if (slot.Status == SlotStatus.Reserved || slot.Status == SlotStatus.Occupied)
            return ServiceResult.Fail(
                $"Spot {slot.SlotNumber} is {SlotDisplay.Label(slot.Status).ToLower()} right now, so it can't be edited.",
                garageId);

        var number = model.SlotNumber.Trim();
        var duplicate = await _db.ParkingSlots.AnyAsync(s =>
            s.SectionId == slot.SectionId && s.Id != slotId && s.SlotNumber == number);
        if (duplicate)
            return ServiceResult.Fail($"Spot number \"{number}\" already exists in this section.", garageId);

        slot.SlotNumber = number;
        slot.SlotType = model.SlotType;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("This spot was just changed by someone else. Please try again.", garageId);
        }

        return ServiceResult.Ok(garageId, $"Spot {number} was updated.");
    }

    public async Task<ServiceResult> ToggleOutOfServiceAsync(int slotId)
    {
        var slot = await _db.ParkingSlots
            .Include(s => s.Section).ThenInclude(sec => sec.Floor)
            .FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null)
            return ServiceResult.Fail("Spot not found.");

        var garageId = slot.Section.Floor.GarageId;

        // Business rule (BR-08 / FR-GAR-10): a reserved or occupied spot can't leave service.
        if (slot.Status != SlotStatus.Available && slot.Status != SlotStatus.OutOfService)
            return ServiceResult.Fail(
                $"Spot {slot.SlotNumber} is {SlotDisplay.Label(slot.Status).ToLower()} right now, so it can't be taken out of service.",
                garageId);

        var newStatus = slot.Status == SlotStatus.Available
            ? SlotStatus.OutOfService
            : SlotStatus.Available;

        // TODO(Mohamed): when SlotService is merged, replace the next line with
        //   await _slotService.ChangeStatusAsync(slot.Id, newStatus);
        // so the change is broadcast to the live board through SignalR.
        slot.Status = newStatus;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail(
                $"Spot {slot.SlotNumber} was just reserved or changed by someone else. Please try again.",
                garageId);
        }

        var message = newStatus == SlotStatus.OutOfService
            ? $"Spot {slot.SlotNumber} is now out of service."
            : $"Spot {slot.SlotNumber} is back in service.";

        return ServiceResult.Ok(garageId, message);
    }

    public async Task<ServiceResult> DeleteSlotAsync(int slotId)
    {
        var slot = await _db.ParkingSlots
            .Include(s => s.Section).ThenInclude(sec => sec.Floor)
            .FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null)
            return ServiceResult.Fail("Spot not found.");

        var garageId = slot.Section.Floor.GarageId;

        var hasReservations = await _db.Reservations.AnyAsync(r => r.SlotId == slotId);
        if (hasReservations)
            return ServiceResult.Fail(
                $"Spot {slot.SlotNumber} has reservation history, so it can't be deleted. Take it out of service instead.",
                garageId);

        _db.ParkingSlots.Remove(slot);
        await _db.SaveChangesAsync();

        return ServiceResult.Ok(garageId, $"Spot {slot.SlotNumber} was deleted.");
    }

    // ------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------

    private async Task<Section?> LoadSectionAsync(int sectionId)
    {
        return await _db.Sections
            .AsNoTracking()
            .Include(s => s.Floor).ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == sectionId);
    }

    private static string SectionLabel(Section section) =>
        $"{section.Floor.Garage.Name} · {section.Floor.Name} · Section {section.Name}";
}
