using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Tests;

public class ReservationServiceTests
{
    private static ReservationService CreateService(TestData data, FakeSlotService slots, int maxActive = 2) =>
        new(data.Db, slots, Options.Create(new ReservationOptions
        {
            HoldMinutes = 15,
            MaxActiveReservationsPerUser = maxActive
        }));

    [Fact]
    public async Task Reserve_available_spot_succeeds_and_marks_it_reserved()
    {
        var data = await TestData.CreateAsync();
        var slots = new FakeSlotService();
        var service = CreateService(data, slots);

        var result = await service.ReserveAsync(TestData.UserId, data.SlotId, data.VehicleId);

        Assert.True(result.Success);
        Assert.Equal(ReservationStatus.Active, result.Value!.Status);
        Assert.InRange((result.Value.ExpiresAt - result.Value.ReservedAt).TotalMinutes, 14.9, 15.1);

        var slot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == data.SlotId);
        Assert.Equal(SlotStatus.Reserved, slot.Status);
        Assert.Contains(data.SlotId, slots.Broadcasts);
    }

    [Theory]
    [InlineData(SlotStatus.Reserved)]
    [InlineData(SlotStatus.Occupied)]
    [InlineData(SlotStatus.OutOfService)]
    public async Task Reserve_spot_that_is_not_available_fails(SlotStatus status)
    {
        var data = await TestData.CreateAsync();
        var slotId = await data.AddSlotAsync(status);
        var service = CreateService(data, new FakeSlotService());

        var result = await service.ReserveAsync(TestData.UserId, slotId, data.VehicleId);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Reserve_with_a_vehicle_that_belongs_to_someone_else_fails()
    {
        var data = await TestData.CreateAsync();
        var service = CreateService(data, new FakeSlotService());

        var result = await service.ReserveAsync("another-user", data.SlotId, data.VehicleId);

        Assert.False(result.Success);
        Assert.Equal("Vehicle not found.", result.Error);
    }

    [Fact]
    public async Task Reserve_over_the_limit_fails()
    {
        var data = await TestData.CreateAsync();
        var service = CreateService(data, new FakeSlotService(), maxActive: 2);

        var slot2 = await data.AddSlotAsync(SlotStatus.Available);
        var slot3 = await data.AddSlotAsync(SlotStatus.Available);
        var vehicle2 = await data.AddVehicleAsync(TestData.UserId);
        var vehicle3 = await data.AddVehicleAsync(TestData.UserId);

        Assert.True((await service.ReserveAsync(TestData.UserId, data.SlotId, data.VehicleId)).Success);
        Assert.True((await service.ReserveAsync(TestData.UserId, slot2, vehicle2)).Success);

        var third = await service.ReserveAsync(TestData.UserId, slot3, vehicle3);

        Assert.False(third.Success);
        Assert.Contains("at most 2", third.Error);
    }

    [Fact]
    public async Task Reserve_with_a_vehicle_that_already_has_an_active_reservation_fails()
    {
        var data = await TestData.CreateAsync();
        var service = CreateService(data, new FakeSlotService());
        var otherSlot = await data.AddSlotAsync(SlotStatus.Available);

        Assert.True((await service.ReserveAsync(TestData.UserId, data.SlotId, data.VehicleId)).Success);

        var second = await service.ReserveAsync(TestData.UserId, otherSlot, data.VehicleId);

        Assert.False(second.Success);
    }

    [Fact]
    public async Task Cancel_active_reservation_frees_the_spot()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.Active, 10);
        var slots = new FakeSlotService();
        var service = CreateService(data, slots);

        var result = await service.CancelAsync(TestData.UserId, reservation.Id);

        Assert.True(result.Success);
        var saved = await data.Db.Reservations.AsNoTracking().FirstAsync(r => r.Id == reservation.Id);
        var slot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == data.SlotId);
        Assert.Equal(ReservationStatus.Cancelled, saved.Status);
        Assert.Equal(SlotStatus.Available, slot.Status);
        Assert.Contains(data.SlotId, slots.Broadcasts);
    }

    [Fact]
    public async Task Cancel_someone_elses_reservation_fails()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.Active, 10);
        var service = CreateService(data, new FakeSlotService());

        var result = await service.CancelAsync("another-user", reservation.Id);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task Cancel_after_check_in_fails()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.CheckedIn, 10);
        var service = CreateService(data, new FakeSlotService());

        var result = await service.CancelAsync(TestData.UserId, reservation.Id);

        Assert.False(result.Success);
    }

    [Fact]
    public async Task ExpireDue_expires_only_overdue_reservations_and_frees_their_spots()
    {
        var data = await TestData.CreateAsync();
        var dueSlot = data.SlotId;
        var freshSlot = await data.AddSlotAsync(SlotStatus.Available);
        var freshVehicle = await data.AddVehicleAsync(TestData.UserId);

        var due = await data.AddReservationAsync(ReservationStatus.Active, -1, dueSlot, data.VehicleId);
        var fresh = await data.AddReservationAsync(ReservationStatus.Active, 10, freshSlot, freshVehicle);

        var slots = new FakeSlotService();
        var service = CreateService(data, slots);

        var count = await service.ExpireDueReservationsAsync();

        Assert.Equal(1, count);

        var dueSaved = await data.Db.Reservations.AsNoTracking().FirstAsync(r => r.Id == due.Id);
        var freshSaved = await data.Db.Reservations.AsNoTracking().FirstAsync(r => r.Id == fresh.Id);
        var dueSpot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == dueSlot);
        var freshSpot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == freshSlot);

        Assert.Equal(ReservationStatus.Expired, dueSaved.Status);
        Assert.Equal(SlotStatus.Available, dueSpot.Status);
        Assert.Equal(ReservationStatus.Active, freshSaved.Status);
        Assert.Equal(SlotStatus.Reserved, freshSpot.Status);
        Assert.Contains(dueSlot, slots.Broadcasts);
    }
}
