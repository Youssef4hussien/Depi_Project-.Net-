using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Tests;

/// <summary>Does nothing except remember which spots were broadcast.</summary>
public class FakeSlotService : ISlotService
{
    public List<int> Broadcasts { get; } = new();

    public Task BroadcastAsync(int slotId)
    {
        Broadcasts.Add(slotId);
        return Task.CompletedTask;
    }

    public Task<List<SlotDto>> GetGarageSlotsAsync(int garageId) => Task.FromResult(new List<SlotDto>());
    public Task<GarageSummaryDto?> GetSummaryAsync(int garageId) => Task.FromResult<GarageSummaryDto?>(null);
    public Task<Result> SetOutOfServiceAsync(int slotId) => Task.FromResult(Result.Ok());
    public Task<Result> ReturnToServiceAsync(int slotId) => Task.FromResult(Result.Ok());
}

/// <summary>An in-memory database with one garage, one regular spot, one driver and one vehicle.</summary>
public class TestData
{
    public const string UserId = "user-1";

    public ApplicationDbContext Db { get; }
    public int GarageId { get; private set; }
    public int SlotId { get; private set; }
    public int VehicleId { get; private set; }

    private int _slotCounter = 1;
    private int _vehicleCounter = 1;
    private int _sectionId;

    private TestData(ApplicationDbContext db) => Db = db;

    public static async Task<TestData> CreateAsync()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var data = new TestData(new ApplicationDbContext(options));
        await data.SeedAsync();
        return data;
    }

    private async Task SeedAsync()
    {
        Db.Users.Add(new ApplicationUser { Id = UserId, UserName = "driver@test.com", Email = "driver@test.com", FullName = "Test Driver" });

        var garage = new Garage { Name = "Test Garage" };
        var floor = new Floor { FloorNumber = 1, Name = "Floor 1" };
        var section = new Section { Name = "A" };
        floor.Sections.Add(section);
        garage.Floors.Add(floor);
        garage.PricingRules.Add(new PricingRule
        {
            SlotType = SlotType.Regular, HourlyRate = 20m, GraceMinutes = 15, PenaltyPerHour = 10m
        });
        Db.Garages.Add(garage);
        await Db.SaveChangesAsync();

        GarageId = garage.Id;
        _sectionId = section.Id;

        SlotId = await AddSlotAsync(SlotStatus.Available);
        VehicleId = await AddVehicleAsync(UserId);

        Db.ChangeTracker.Clear();
    }

    public async Task<int> AddSlotAsync(SlotStatus status)
    {
        var slot = new ParkingSlot
        {
            SectionId = _sectionId,
            SlotNumber = "A-" + (_slotCounter++).ToString("00"),
            SlotType = SlotType.Regular,
            Status = status,
            RowVersion = new byte[] { 1 }
        };
        Db.ParkingSlots.Add(slot);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return slot.Id;
    }

    public async Task<int> AddVehicleAsync(string userId)
    {
        var vehicle = new Vehicle { UserId = userId, PlateNumber = "PLATE" + (_vehicleCounter++) };
        Db.Vehicles.Add(vehicle);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return vehicle.Id;
    }

    /// <summary>Adds a reservation and sets the spot status that matches it.</summary>
    public async Task<Reservation> AddReservationAsync(
        ReservationStatus status, int minutesUntilExpiry, int? slotId = null, int? vehicleId = null)
    {
        var reservation = new Reservation
        {
            UserId = UserId,
            SlotId = slotId ?? SlotId,
            VehicleId = vehicleId ?? VehicleId,
            ReservedAt = DateTime.UtcNow.AddMinutes(-5),
            ExpiresAt = DateTime.UtcNow.AddMinutes(minutesUntilExpiry),
            Status = status
        };
        Db.Reservations.Add(reservation);

        var slot = await Db.ParkingSlots.FirstAsync(s => s.Id == reservation.SlotId);
        slot.Status = status == ReservationStatus.Active ? SlotStatus.Reserved
                    : status == ReservationStatus.CheckedIn ? SlotStatus.Occupied
                    : slot.Status;

        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return reservation;
    }
}
