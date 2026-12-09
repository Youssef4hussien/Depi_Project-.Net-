using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public class SlotService : ISlotService
{
    private readonly ApplicationDbContext _context;

    public SlotService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Garage>> GetGaragesAsync()
    {
        return await _context.Garages
            .Where(g => g.IsActive)
            .Include(g => g.Floors.OrderBy(f => f.FloorNumber))
                .ThenInclude(f => f.Sections)
            .OrderBy(g => g.Name)
            .ToListAsync();
    }

    public async Task<List<SlotBoardItemDto>> GetBoardSlotsAsync(int? garageId = null, int? floorId = null, SlotStatus? status = null)
    {
        var query = _context.ParkingSlots
            .AsNoTracking()
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Floor)
                    .ThenInclude(f => f.Garage)
            .AsQueryable();

        if (garageId.HasValue)
            query = query.Where(s => s.Section.Floor.GarageId == garageId.Value);

        if (floorId.HasValue)
            query = query.Where(s => s.Section.FloorId == floorId.Value);

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        var slots = await query
            .OrderBy(s => s.Section.Floor.Garage.Name)
            .ThenBy(s => s.Section.Floor.FloorNumber)
            .ThenBy(s => s.Section.Name)
            .ThenBy(s => s.SlotNumber)
            .ToListAsync();

        var slotIds = slots.Select(s => s.Id).ToList();

        var activeSessions = await _context.ParkingSessions
            .AsNoTracking()
            .Include(ps => ps.Reservation)
                .ThenInclude(r => r.Vehicle)
            .Where(ps => ps.ExitTime == null && slotIds.Contains(ps.Reservation.SlotId))
            .ToListAsync();

        var sessionBySlotId = activeSessions
            .GroupBy(ps => ps.Reservation.SlotId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(x => x.EntryTime).First());

        return slots.Select(s =>
        {
            sessionBySlotId.TryGetValue(s.Id, out var activeSession);
            return new SlotBoardItemDto(
                s.Id,
                s.SlotNumber,
                s.SlotType,
                s.Status,
                s.SectionId,
                s.Section.Name,
                s.Section.FloorId,
                s.Section.Floor.Name,
                s.Section.Floor.FloorNumber,
                s.Section.Floor.GarageId,
                s.Section.Floor.Garage.Name,
                activeSession?.Reservation?.Vehicle?.PlateNumber,
                activeSession?.EntryTime
            );
        }).ToList();
    }

    public async Task<List<ActiveSessionItemDto>> GetActiveSessionsAsync(int? garageId = null, string? plateSearch = null)
    {
        var query = _context.ParkingSessions
            .AsNoTracking()
            .Include(ps => ps.Reservation)
                .ThenInclude(r => r.Vehicle)
            .Include(ps => ps.Reservation)
                .ThenInclude(r => r.Slot)
                    .ThenInclude(s => s.Section)
                        .ThenInclude(sec => sec.Floor)
                            .ThenInclude(f => f.Garage)
            .Where(ps => ps.ExitTime == null)
            .AsQueryable();

        if (garageId.HasValue)
            query = query.Where(ps => ps.Reservation.Slot.Section.Floor.GarageId == garageId.Value);

        if (!string.IsNullOrWhiteSpace(plateSearch))
        {
            var term = plateSearch.Trim().ToLower();
            query = query.Where(ps => ps.Reservation.Vehicle.PlateNumber.ToLower().Contains(term));
        }

        var sessions = await query
            .OrderByDescending(ps => ps.EntryTime)
            .ToListAsync();

        return sessions.Select(ps => new ActiveSessionItemDto(
            ps.Id,
            ps.ReservationId,
            ps.Reservation.SlotId,
            ps.Reservation.Slot.SlotNumber,
            ps.Reservation.Slot.SlotType,
            ps.Reservation.Slot.Section.Name,
            ps.Reservation.Slot.Section.Floor.Name,
            ps.Reservation.Slot.Section.Floor.Garage.Name,
            ps.Reservation.Vehicle.PlateNumber,
            ps.EntryTime
        )).ToList();
    }

    public async Task<List<ParkingSlot>> GetAvailableSlotsForEntryAsync(int? garageId = null, SlotType? slotType = null)
    {
        var query = _context.ParkingSlots
            .AsNoTracking()
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Floor)
                    .ThenInclude(f => f.Garage)
            .Where(s => s.Status == SlotStatus.Available)
            .AsQueryable();

        if (garageId.HasValue)
            query = query.Where(s => s.Section.Floor.GarageId == garageId.Value);

        if (slotType.HasValue)
            query = query.Where(s => s.SlotType == slotType.Value);

        return await query
            .OrderBy(s => s.Section.Floor.FloorNumber)
            .ThenBy(s => s.Section.Name)
            .ThenBy(s => s.SlotNumber)
            .ToListAsync();
    }

    public async Task<SlotActionResult> CheckInSlotAsync(int slotId, string plateNumber, string? userId = null)
    {
        plateNumber = plateNumber.Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(plateNumber))
            return new SlotActionResult(false, "Plate number is required.");

        var slot = await _context.ParkingSlots
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Floor)
                    .ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == slotId);

        if (slot == null)
            return new SlotActionResult(false, "Parking slot not found.");

        if (slot.Status != SlotStatus.Available)
            return new SlotActionResult(false, $"Slot {slot.SlotNumber} is currently {slot.Status}.");

        var resolvedUserId = userId;
        if (string.IsNullOrWhiteSpace(resolvedUserId))
        {
            resolvedUserId = await _context.Users.Select(u => u.Id).FirstOrDefaultAsync();
        }

        if (string.IsNullOrWhiteSpace(resolvedUserId))
            return new SlotActionResult(false, "No user account available to associate with this session.");

        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(v => v.PlateNumber.ToUpper() == plateNumber);

        if (vehicle == null)
        {
            vehicle = new Vehicle
            {
                PlateNumber = plateNumber,
                UserId = resolvedUserId,
                Model = "Walk-in Vehicle"
            };
            _context.Vehicles.Add(vehicle);
            await _context.SaveChangesAsync();
        }

        var now = DateTime.UtcNow;
        var reservation = new Reservation
        {
            UserId = vehicle.UserId,
            SlotId = slot.Id,
            VehicleId = vehicle.Id,
            ReservedAt = now,
            ExpiresAt = now.AddHours(2),
            Status = ReservationStatus.CheckedIn
        };
        _context.Reservations.Add(reservation);

        var session = new ParkingSession
        {
            Reservation = reservation,
            EntryTime = now
        };
        _context.ParkingSessions.Add(session);

        slot.Status = SlotStatus.Occupied;

        await _context.SaveChangesAsync();

        return new SlotActionResult(true, $"Checked in {plateNumber} at slot {slot.SlotNumber}.", slot, session);
    }

    public async Task<SlotActionResult> CheckOutSlotAsync(int slotId, PaymentMethod paymentMethod = PaymentMethod.Cash)
    {
        var slot = await _context.ParkingSlots
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Floor)
                    .ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == slotId);

        if (slot == null)
            return new SlotActionResult(false, "Parking slot not found.");

        var activeSession = await _context.ParkingSessions
            .Include(ps => ps.Reservation)
                .ThenInclude(r => r.Vehicle)
            .Include(ps => ps.Invoice)
            .Where(ps => ps.ExitTime == null && ps.Reservation.SlotId == slotId)
            .OrderByDescending(ps => ps.EntryTime)
            .FirstOrDefaultAsync();

        var now = DateTime.UtcNow;

        if (activeSession != null)
        {
            activeSession.ExitTime = now;
            activeSession.Reservation.Status = ReservationStatus.Completed;

            var rule = await _context.PricingRules
                .FirstOrDefaultAsync(pr => pr.GarageId == slot.Section.Floor.GarageId && pr.SlotType == slot.SlotType);

            var hourlyRate = rule?.HourlyRate ?? 10m;
            var elapsedMinutes = Math.Max(1, (now - activeSession.EntryTime).TotalMinutes);
            var billedHours = Math.Max(1, (int)Math.Ceiling(elapsedMinutes / 60.0));
            var amount = billedHours * hourlyRate;

            if (activeSession.Invoice == null)
            {
                activeSession.Invoice = new Invoice
                {
                    Session = activeSession,
                    BilledHours = billedHours,
                    Amount = amount,
                    Penalty = 0m,
                    Total = amount,
                    PaymentMethod = paymentMethod,
                    PaidAt = now
                };
            }
        }

        slot.Status = SlotStatus.Available;
        await _context.SaveChangesAsync();

        return new SlotActionResult(true, $"Checked out slot {slot.SlotNumber}. Slot is now Available.", slot, activeSession);
    }

    public async Task<SlotActionResult> ChangeSlotStatusAsync(int slotId, SlotStatus newStatus)
    {
        var slot = await _context.ParkingSlots
            .Include(s => s.Section)
                .ThenInclude(sec => sec.Floor)
                    .ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == slotId);

        if (slot == null)
            return new SlotActionResult(false, "Parking slot not found.");

        slot.Status = newStatus;
        await _context.SaveChangesAsync();

        return new SlotActionResult(true, $"Slot {slot.SlotNumber} status updated to {newStatus}.", slot);
    }
}