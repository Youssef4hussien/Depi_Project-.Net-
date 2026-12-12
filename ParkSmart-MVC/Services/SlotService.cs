using Microsoft.AspNetCore.SignalR;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Hubs;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public interface ISlotService
{
    Task<List<SlotDto>> GetGarageSlotsAsync(int garageId);
    Task<GarageSummaryDto?> GetSummaryAsync(int garageId);

    /// <summary>Admin: take a free spot out of service (not allowed while Reserved or Occupied).</summary>
    Task<Result> SetOutOfServiceAsync(int slotId);

    /// <summary>Admin: put an out-of-service spot back to Available.</summary>
    Task<Result> ReturnToServiceAsync(int slotId);

    /// <summary>
    /// Pushes the CURRENT status of the spot (and the garage counters) to every client watching the garage.
    /// Call it after SaveChanges whenever a spot status changes.
    /// </summary>
    Task BroadcastAsync(int slotId);
}

public class SlotService : ISlotService
{
    private readonly ApplicationDbContext _db;
    private readonly IHubContext<ParkingHub> _hub;
    private readonly ILogger<SlotService> _logger;

    public SlotService(ApplicationDbContext db, IHubContext<ParkingHub> hub, ILogger<SlotService> logger)
    {
        _db = db;
        _hub = hub;
        _logger = logger;
    }

    public Task<List<SlotDto>> GetGarageSlotsAsync(int garageId) =>
        _db.ParkingSlots.AsNoTracking()
            .Where(s => s.Section.Floor.GarageId == garageId)
            .OrderBy(s => s.Section.Floor.FloorNumber).ThenBy(s => s.SlotNumber)
            .Select(s => new SlotDto(
                s.Id, s.SlotNumber, s.SlotType, s.Status,
                s.SectionId, s.Section.Name, s.Section.Floor.FloorNumber, s.Section.Floor.Name))
            .ToListAsync();

    public async Task<GarageSummaryDto?> GetSummaryAsync(int garageId)
    {
        var name = await _db.Garages.AsNoTracking()
            .Where(g => g.Id == garageId)
            .Select(g => g.Name)
            .FirstOrDefaultAsync();

        if (name == null) return null;

        var rows = await _db.ParkingSlots.AsNoTracking()
            .Where(s => s.Section.Floor.GarageId == garageId)
            .GroupBy(s => new { s.Section.Floor.FloorNumber, s.Status })
            .Select(g => new { g.Key.FloorNumber, g.Key.Status, Count = g.Count() })
            .ToListAsync();

        var floors = rows
            .GroupBy(r => r.FloorNumber)
            .OrderBy(g => g.Key)
            .Select(g => new FloorSummaryDto(
                g.Key,
                g.Where(x => x.Status == SlotStatus.Available).Sum(x => x.Count),
                g.Where(x => x.Status == SlotStatus.Reserved).Sum(x => x.Count),
                g.Where(x => x.Status == SlotStatus.Occupied).Sum(x => x.Count),
                g.Where(x => x.Status == SlotStatus.OutOfService).Sum(x => x.Count)))
            .ToList();

        return new GarageSummaryDto(
            garageId, name,
            floors.Sum(f => f.Available), floors.Sum(f => f.Reserved),
            floors.Sum(f => f.Occupied), floors.Sum(f => f.OutOfService),
            floors);
    }

    public async Task<Result> SetOutOfServiceAsync(int slotId)
    {
        var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return Result.Fail("Spot not found.");

        if (slot.Status == SlotStatus.Reserved || slot.Status == SlotStatus.Occupied)
            return Result.Fail("A reserved or occupied spot cannot be taken out of service.");

        slot.Status = SlotStatus.OutOfService;

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("The spot status just changed. Please refresh and try again.");
        }

        await BroadcastAsync(slotId);
        return Result.Ok();
    }

    public async Task<Result> ReturnToServiceAsync(int slotId)
    {
        var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null) return Result.Fail("Spot not found.");

        if (slot.Status != SlotStatus.OutOfService)
            return Result.Fail("Only an out-of-service spot can be returned to service.");

        slot.Status = SlotStatus.Available;

        try { await _db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("The spot status just changed. Please refresh and try again.");
        }

        await BroadcastAsync(slotId);
        return Result.Ok();
    }

    public async Task BroadcastAsync(int slotId)
    {
        try
        {
            var info = await _db.ParkingSlots.AsNoTracking()
                .Where(s => s.Id == slotId)
                .Select(s => new
                {
                    s.Id,
                    s.SlotNumber,
                    s.Status,
                    GarageId = s.Section.Floor.GarageId,
                    s.Section.Floor.FloorNumber
                })
                .FirstOrDefaultAsync();

            if (info == null) return;

            var group = _hub.Clients.Group(ParkingHub.GroupName(info.GarageId));

            await group.SendAsync("SlotStatusChanged", new
            {
                slotId = info.Id,
                slotNumber = info.SlotNumber,
                status = info.Status.ToString(),
                floorNumber = info.FloorNumber,
                garageId = info.GarageId
            });

            var summary = await GetSummaryAsync(info.GarageId);
            if (summary != null)
                await group.SendAsync("CountersUpdated", summary);
        }
        catch (Exception ex)
        {
            // A failed live update must never break the reservation / check-in flow.
            _logger.LogWarning(ex, "Failed to broadcast status of slot {SlotId}", slotId);
        }
    }
}
