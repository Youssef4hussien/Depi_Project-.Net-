using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public interface ISessionService
{
    /// <summary>Finds active or checked-in reservations by reservation number or plate number.</summary>
    Task<List<ReservationLookupDto>> SearchAsync(string query);

    /// <summary>Check-in. Returns the new session id.</summary>
    Task<Result<int>> CheckInAsync(int reservationId);

    /// <summary>Check-out. Calculates the fee and creates the invoice. Returns the invoice id.</summary>
    Task<Result<int>> CheckOutAsync(int sessionId, PaymentMethod method);
}

public class SessionService : ISessionService
{
    private readonly ApplicationDbContext _db;
    private readonly ISlotService _slots;
    private readonly IPricingService _pricing;

    public SessionService(ApplicationDbContext db, ISlotService slots, IPricingService pricing)
    {
        _db = db;
        _slots = slots;
        _pricing = pricing;
    }

    public async Task<List<ReservationLookupDto>> SearchAsync(string query)
    {
        var q = (query ?? "").Trim();

        // Open = waiting for check-in, or currently parked
        var reservations = _db.Reservations.AsNoTracking()
            .Where(r => r.Status == ReservationStatus.Active || r.Status == ReservationStatus.CheckedIn);

        // An empty search lists all open reservations
        if (q.Length > 0)
        {
            reservations = int.TryParse(q, out var id)
                ? reservations.Where(r => r.Id == id || r.Vehicle.PlateNumber.Contains(q))
                : reservations.Where(r => r.Vehicle.PlateNumber.Contains(q));
        }

        return await reservations
            .OrderBy(r => r.ExpiresAt)
            .Take(50)
            .Select(r => new ReservationLookupDto(
                r.Id,
                r.Vehicle.PlateNumber,
                r.User.FullName,
                r.Slot.SlotNumber,
                r.Slot.Section.Floor.Garage.Name,
                r.Status,
                r.ExpiresAt,
                r.Session == null ? (int?)null : r.Session.Id))
            .ToListAsync();
    }

    public async Task<Result<int>> CheckInAsync(int reservationId)
    {
        var reservation = await _db.Reservations
            .Include(r => r.Slot)
            .FirstOrDefaultAsync(r => r.Id == reservationId);

        if (reservation == null)
            return Result<int>.Fail("Reservation not found.");
        if (reservation.Status != ReservationStatus.Active)
            return Result<int>.Fail("Only an active reservation can be checked in.");
        if (reservation.ExpiresAt <= DateTime.UtcNow)
            return Result<int>.Fail("This reservation has expired.");

        var session = new ParkingSession
        {
            ReservationId = reservation.Id,
            EntryTime = DateTime.UtcNow
        };
        _db.ParkingSessions.Add(session);

        reservation.Status = ReservationStatus.CheckedIn;
        reservation.Slot.Status = SlotStatus.Occupied;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // Most likely the reservation expired at the same moment.
            return Result<int>.Fail("The spot status just changed. Please search again.");
        }

        await _slots.BroadcastAsync(reservation.SlotId);
        return Result<int>.Ok(session.Id);
    }

    public async Task<Result<int>> CheckOutAsync(int sessionId, PaymentMethod method)
    {
        var session = await _db.ParkingSessions
            .Include(s => s.Reservation).ThenInclude(r => r.Slot)
            .FirstOrDefaultAsync(s => s.Id == sessionId);

        if (session == null)
            return Result<int>.Fail("Session not found.");
        if (session.ExitTime != null)
            return Result<int>.Fail("This session is already closed.");

        var exit = DateTime.UtcNow;

        FeeResult fee;
        try
        {
            fee = await _pricing.CalculateAsync(session.Reservation.SlotId, session.EntryTime, exit);
        }
        catch (InvalidOperationException ex)
        {
            return Result<int>.Fail(ex.Message);
        }

        session.ExitTime = exit;

        var invoice = new Invoice
        {
            SessionId = session.Id,
            BilledHours = fee.BilledHours,
            Amount = fee.Amount,
            Penalty = 0m,
            Total = fee.Amount,
            PaymentMethod = method,
            PaidAt = exit
        };
        _db.Invoices.Add(invoice);

        session.Reservation.Status = ReservationStatus.Completed;
        session.Reservation.Slot.Status = SlotStatus.Available;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return Result<int>.Fail("The session just changed. Please refresh and try again.");
        }

        await _slots.BroadcastAsync(session.Reservation.SlotId);
        return Result<int>.Ok(invoice.Id);
    }
}
