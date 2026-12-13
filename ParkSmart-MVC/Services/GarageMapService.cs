using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public class GarageMapService : IGarageMapService
{
    private readonly ApplicationDbContext _db;

    public GarageMapService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<GarageCardViewModel>> GetActiveGaragesAsync()
    {
        return await _db.Garages
            .AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.Name)
            .Select(g => new GarageCardViewModel
            {
                Id = g.Id,
                Name = g.Name,
                Address = g.Address,
                City = g.City,
                TotalSlots = g.Floors.SelectMany(f => f.Sections).SelectMany(s => s.Slots).Count(),
                AvailableSlots = g.Floors.SelectMany(f => f.Sections).SelectMany(s => s.Slots)
                    .Count(sl => sl.Status == SlotStatus.Available)
            })
            .ToListAsync();
    }

    public async Task<GarageMapViewModel?> GetMapAsync(int garageId, SlotType? typeFilter)
    {
        var garage = await _db.Garages
            .AsNoTracking()
            .Include(g => g.Floors)
                .ThenInclude(f => f.Sections)
                    .ThenInclude(s => s.Slots)
            .AsSplitQuery()
            .FirstOrDefaultAsync(g => g.Id == garageId && g.IsActive);

        if (garage == null)
            return null;

        var vm = new GarageMapViewModel
        {
            GarageId = garage.Id,
            Name = garage.Name,
            Address = garage.Address,
            City = garage.City,
            TypeFilter = typeFilter
        };

        foreach (var floor in garage.Floors.OrderBy(f => f.FloorNumber))
        {
            var floorVm = new FloorMapViewModel
            {
                FloorNumber = floor.FloorNumber,
                Name = floor.Name
            };

            foreach (var section in floor.Sections.OrderBy(s => s.Name))
            {
                var slots = section.Slots
                    .Where(s => typeFilter == null || s.SlotType == typeFilter)
                    .OrderBy(s => s.SlotNumber)
                    .Select(s => new SlotCellViewModel
                    {
                        Id = s.Id,
                        SlotNumber = s.SlotNumber,
                        SlotType = s.SlotType,
                        Status = s.Status
                    })
                    .ToList();

                // When filtering by type, hide sections that have nothing to show.
                if (typeFilter != null && slots.Count == 0)
                    continue;

                floorVm.Sections.Add(new SectionMapViewModel { Name = section.Name, Slots = slots });
            }

            if (typeFilter != null && floorVm.Sections.Count == 0)
                continue;

            vm.Floors.Add(floorVm);
        }

        var shown = vm.Floors.SelectMany(f => f.Sections).SelectMany(s => s.Slots).ToList();
        vm.Available = shown.Count(s => s.Status == SlotStatus.Available);
        vm.Reserved = shown.Count(s => s.Status == SlotStatus.Reserved);
        vm.Occupied = shown.Count(s => s.Status == SlotStatus.Occupied);
        vm.OutOfService = shown.Count(s => s.Status == SlotStatus.OutOfService);

        return vm;
    }
}
