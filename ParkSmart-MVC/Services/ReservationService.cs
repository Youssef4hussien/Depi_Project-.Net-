using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

/// <summary>Settings. The defaults apply when there is no "Reservation" section in appsettings.json.</summary>
public class ReservationOptions
{
    public int HoldMinutes { get; set; } = 15;
    public int MaxActivePerUser { get; set; } = 2;
}

public class ReservationService : IReservationService
{
    private readonly ApplicationDbContext _db;
    private readonly ReservationOptions _options;

    public ReservationService(ApplicationDbContext db, IOptions<ReservationOptions> options)
    {
        _db = db;
        _options = options.Value;
    }

    public async Task<ReserveViewModel?> GetReserveFormAsync(int slotId, string userId)
    {
        var slot = await LoadSlotAsync(slotId);
        if (slot == null) return null;

        var vehicles = await _db.Vehicles
            .Where(v => v.UserId == userId)
            .OrderBy(v => v.PlateNumber)
            .Select(v => new SelectListItem(v.PlateNumber + (v.Model != null ? " - " + v.Model : ""), v.Id.ToString()))
            .ToListAsync();

        return new ReserveViewModel
        {
            SlotId = slot.Id,
            GarageName = slot.Section.Floor.Garage.Name,
            SlotNumber = slot.SlotNumber,
            SlotType = slot.SlotType,
            SlotStatus = slot.Status,
            HoldMinutes = _options.HoldMinutes,
            Vehicles = vehicles
        };
    }

    public async Task<ServiceResult> ReserveAsync(string userId, int slotId, int vehicleId)
    {
        // Rule: a driver can hold only a limited number of active reservations.
        var activeCount = await _db.Reservations
            .CountAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active);
        if (activeCount >= _options.MaxActivePerUser)
            return ServiceResult.Fail($"You already have {activeCount} active reservations. Cancel one or wait for it to finish.");

        // Ownership: the vehicle must belong to this driver.
        var vehicle = await _db.Vehicles.FirstOrDefaultAsync(v => v.Id == vehicleId && v.UserId == userId);
        if (vehicle == null)
            return ServiceResult.Fail("Please choose one of your own vehicles.");

        var slot = await LoadSlotAsync(slotId);
        if (slot == null)
            return ServiceResult.Fail("This spot does not exist.");
        if (!slot.Section.Floor.Garage.IsActive)
            return ServiceResult.Fail("This garage is not active.");
        if (slot.Status != SlotStatus.Available)
            return ServiceResult.Fail("This spot is no longer available.");

        var now = DateTime.UtcNow;
        slot.Status = SlotStatus.Reserved;
        _db.Reservations.Add(new Reservation
        {
            UserId = userId,
            SlotId = slot.Id,
            VehicleId = vehicle.Id,
            ReservedAt = now,
            ExpiresAt = now.AddMinutes(_options.HoldMinutes),
            Status = ReservationStatus.Active
        });

        try
        {
            // One SaveChanges = one database transaction: the spot update and the new
            // reservation are saved together or not at all. EF adds "WHERE RowVersion = <old>"
            // to the spot update, so if another driver changed the spot first, it throws.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("Sorry, someone else just reserved this spot. Please choose another one.");
        }

        // TODO (with Mohamed Khaled): broadcast "SlotStatusChanged" here, after the save succeeded.
        return ServiceResult.Ok(slot.Section.Floor.GarageId,
            $"Spot {slot.SlotNumber} is reserved for {_options.HoldMinutes} minutes. Please arrive before the timer ends.");
    }

    public async Task<ServiceResult> CancelAsync(string userId, int reservationId)
    {
        // Filtering by UserId means a driver can never cancel someone else's reservation.
        var reservation = await _db.Reservations
            .Include(r => r.Slot)
            .FirstOrDefaultAsync(r => r.Id == reservationId && r.UserId == userId);

        if (reservation == null)
            return ServiceResult.Fail("Reservation not found.");
        if (reservation.Status != ReservationStatus.Active)
            return ServiceResult.Fail("Only an active reservation can be cancelled (not after check-in).");

        reservation.Status = ReservationStatus.Cancelled;
        if (reservation.Slot.Status == SlotStatus.Reserved)
            reservation.Slot.Status = SlotStatus.Available;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Fail("The reservation changed while cancelling. Please try again.");
        }

        // TODO (with Mohamed Khaled): broadcast the spot as Available.
        return ServiceResult.Ok(message: "Reservation cancelled. The spot is available again.");
    }

    public async Task<List<ReservationItemViewModel>> GetMyReservationsAsync(string userId)
    {
        var rows = await _db.Reservations
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.ReservedAt)
            .Select(r => new
            {
                r.Id,
                GarageName = r.Slot.Section.Floor.Garage.Name,
                r.Slot.SlotNumber,
                r.Vehicle.PlateNumber,
                r.Status,
                r.ReservedAt,
                r.ExpiresAt
            })
            .ToListAsync();

        // SQL Server returns DateTime with Kind=Unspecified. We mark it as UTC so that
        // ToString("o") ends with "Z" and the browser does not treat it as local time.
        return rows.Select(x => new ReservationItemViewModel
        {
            Id = x.Id,
            GarageName = x.GarageName,
            SlotNumber = x.SlotNumber,
            PlateNumber = x.PlateNumber,
            Status = x.Status,
            ReservedAtUtc = DateTime.SpecifyKind(x.ReservedAt, DateTimeKind.Utc),
            ExpiresAtIso = DateTime.SpecifyKind(x.ExpiresAt, DateTimeKind.Utc).ToString("o")
        }).ToList();
    }

    public async Task<int> ExpireOverdueAsync()
    {
        var now = DateTime.UtcNow;
        var overdue = await _db.Reservations
            .Include(r => r.Slot)
            .Where(r => r.Status == ReservationStatus.Active && r.ExpiresAt <= now)
            .ToListAsync();

        if (overdue.Count == 0) return 0;

        foreach (var reservation in overdue)
        {
            reservation.Status = ReservationStatus.Expired;
            if (reservation.Slot.Status == SlotStatus.Reserved)
                reservation.Slot.Status = SlotStatus.Available;
        }

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // A spot changed at the same moment (for example a check-in). Do nothing:
            // the next run (30 seconds later) will check again.
            return 0;
        }

        // TODO (with Mohamed Khaled): broadcast each freed spot as Available.
        return overdue.Count;
    }

    private Task<ParkingSlot?> LoadSlotAsync(int slotId) =>
        _db.ParkingSlots
            .Include(s => s.Section).ThenInclude(sec => sec.Floor).ThenInclude(f => f.Garage)
            .FirstOrDefaultAsync(s => s.Id == slotId);
}
