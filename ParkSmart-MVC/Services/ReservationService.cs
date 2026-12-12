using Microsoft.Extensions.Options;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public interface IReservationService
{
    Task<Result<Reservation>> ReserveAsync(string userId, int slotId, int vehicleId);
    Task<Result> CancelAsync(string userId, int reservationId);
    Task<List<ReservationDto>> GetUserReservationsAsync(string userId);

    /// <summary>Expires every active reservation whose time has run out. Returns how many were expired.</summary>
    Task<int> ExpireDueReservationsAsync(CancellationToken ct = default);
}

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;
    private readonly ISlotService _slots;
    private readonly ReservationOptions _options;

    public ReservationService(ApplicationDbContext db, ISlotService slots, IOptions<ReservationOptions> options)
    {
        _db = db;
        _slots = slots;
        _options = options.Value;
    }

    public async Task<Result<Reservation>> ReserveAsync(string userId, int slotId, int vehicleId)
    {
        // 1) The vehicle must belong to the driver
        var vehicle = await _db.Vehicles.AsNoTracking()
            .FirstOrDefaultAsync(v => v.Id == vehicleId && v.UserId == userId);
        if (vehicle == null)
            return Result<Reservation>.Fail("Vehicle not found.");

        // 2) Business rules: reservation limit, one active reservation per vehicle
        var activeCount = await _db.Reservations
            .CountAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active);
        if (activeCount >= _options.MaxActiveReservationsPerUser)
            return Result<Reservation>.Fail(
                $"You can have at most {_options.MaxActiveReservationsPerUser} active reservations.");

        var vehicleBusy = await _db.Reservations.AnyAsync(r =>
            r.VehicleId == vehicleId &&
            (r.Status == ReservationStatus.Active || r.Status == ReservationStatus.CheckedIn));
        if (vehicleBusy)
            return Result<Reservation>.Fail("This vehicle already has an active reservation or session.");

        // 3) The spot must be available
        var slot = await _db.ParkingSlots.FirstOrDefaultAsync(s => s.Id == slotId);
        if (slot == null)
            return Result<Reservation>.Fail("Spot not found.");
        if (slot.Status != SlotStatus.Available)
            return Result<Reservation>.Fail("This spot is not available.");

        // 4) Reserve. The slot's RowVersion makes SaveChanges fail if someone else
        //    changed the spot after we loaded it (prevents double booking).
        var now = DateTime.UtcNow;
        slot.Status = SlotStatus.Reserved;

        var reservation = new Reservation
        {
            UserId = userId,
            SlotId = slotId,
            VehicleId = vehicleId,
            ReservedAt = now,
            ExpiresAt = now.AddMinutes(_options.HoldMinutes),
            Status = ReservationStatus.Active
        };
        _db.Reservations.Add(reservation);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<Reservation>.Fail("This spot was just taken. Please choose another.");
        }

        await _slots.BroadcastAsync(slotId);
        return Result<Reservation>.Ok(reservation);
    }

    public async Task<Result> CancelAsync(string userId, int reservationId)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Slot)
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId);

        if (reservation == null)
            return Result.Fail("Reservation not found.");
        if (reservation.Status != ReservationStatus.Active)
            return Result.Fail("Only an active reservation can be cancelled (before check-in).");

        reservation.Status = ReservationStatus.Cancelled;
        if (reservation.Slot.Status == SlotStatus.Reserved)
            reservation.Slot.Status = SlotStatus.Available;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result.Fail("The reservation just changed. Please refresh and try again.");
        }

        await _slots.BroadcastAsync(reservation.SlotId);
        return Result.Ok();
    }

    public Task<List<ReservationDto>> GetUserReservationsAsync(string userId) =>
        _db.Reservations.AsNoTracking()
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.ReservedAt)
            .Select(r => new ReservationDto(
                r.Id,
                r.Slot.SlotNumber,
                r.Slot.Section.Floor.Garage.Name,
                r.Slot.Section.Floor.Name,
                r.Vehicle.PlateNumber,
                r.Status,
                r.ReservedAt,
                r.ExpiresAt))
            .ToListAsync();

    public async Task<int> ExpireDueReservationsAsync(CancellationToken ct = default)
    {
        var now = DateTime.UtcNow;

        var dueIds = await _db.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt <= now)
            .Select(r => r.Id)
            .ToListAsync(ct);

        var expired = 0;

        foreach (var id in dueIds)
        {
            _db.ChangeTracker.Clear();

            var reservation = await _db.Reservations
                .Include(r => r.Slot)
                .FirstOrDefaultAsync(r => r.Id == id && r.Status == ReservationStatus.Active, ct);
            if (reservation == null) continue;

            reservation.Status = ReservationStatus.Expired;
            if (reservation.Slot.Status == SlotStatus.Reserved)
                reservation.Slot.Status = SlotStatus.Available;

            try
            {
                await _db.SaveChangesAsync(ct);
                expired++;
                await _slots.BroadcastAsync(reservation.SlotId);
            }
            catch (DbUpdateConcurrencyException)
            {
                // The spot changed at the same moment (for example a check-in). Skip; next cycle retries.
                _db.ChangeTracker.Clear();
            }
        }

        return expired;
    }
}
