using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Tests;

public class SessionServiceTests
{
    private static SessionService CreateService(TestData data, FakeSlotService slots) =>
        new(data.Db, slots, new PricingService(data.Db));

    private static async Task<ParkingSession> AddSessionAsync(TestData data, int minutesAgo)
    {
        var reservation = await data.AddReservationAsync(ReservationStatus.CheckedIn, 10);
        var session = new ParkingSession
        {
            ReservationId = reservation.Id,
            EntryTime = DateTime.UtcNow.AddMinutes(-minutesAgo)
        };
        data.Db.ParkingSessions.Add(session);
        await data.Db.SaveChangesAsync();
        data.Db.ChangeTracker.Clear();
        return session;
    }

    [Fact]
    public async Task CheckIn_active_reservation_opens_a_session_and_occupies_the_spot()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.Active, 10);
        var slots = new FakeSlotService();
        var service = CreateService(data, slots);

        var result = await service.CheckInAsync(reservation.Id);

        Assert.True(result.Success);
        var saved = await data.Db.Reservations.AsNoTracking().FirstAsync(r => r.Id == reservation.Id);
        var slot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == data.SlotId);
        var session = await data.Db.ParkingSessions.AsNoTracking().FirstAsync(s => s.Id == result.Value);
        Assert.Equal(ReservationStatus.CheckedIn, saved.Status);
        Assert.Equal(SlotStatus.Occupied, slot.Status);
        Assert.Null(session.ExitTime);
        Assert.Contains(data.SlotId, slots.Broadcasts);
    }

    [Fact]
    public async Task CheckIn_expired_reservation_fails()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.Active, -1);
        var service = CreateService(data, new FakeSlotService());

        var result = await service.CheckInAsync(reservation.Id);

        Assert.False(result.Success);
        Assert.Equal("This reservation has expired.", result.Error);
    }

    [Fact]
    public async Task CheckIn_twice_fails_the_second_time()
    {
        var data = await TestData.CreateAsync();
        var reservation = await data.AddReservationAsync(ReservationStatus.Active, 10);
        var service = CreateService(data, new FakeSlotService());

        Assert.True((await service.CheckInAsync(reservation.Id)).Success);
        var second = await service.CheckInAsync(reservation.Id);

        Assert.False(second.Success);
    }

    [Fact]
    public async Task CheckOut_after_70_minutes_bills_two_hours_and_frees_the_spot()
    {
        var data = await TestData.CreateAsync();
        var session = await AddSessionAsync(data, minutesAgo: 70);
        var slots = new FakeSlotService();
        var service = CreateService(data, slots);

        var result = await service.CheckOutAsync(session.Id, PaymentMethod.Cash);

        Assert.True(result.Success);
        var invoice = await data.Db.Invoices.AsNoTracking().FirstAsync(i => i.Id == result.Value);
        Assert.Equal(2, invoice.BilledHours);
        Assert.Equal(40m, invoice.Total);
        Assert.Equal(PaymentMethod.Cash, invoice.PaymentMethod);

        var slot = await data.Db.ParkingSlots.AsNoTracking().FirstAsync(s => s.Id == data.SlotId);
        var reservation = await data.Db.Reservations.AsNoTracking().FirstAsync(r => r.Id == session.ReservationId);
        var closed = await data.Db.ParkingSessions.AsNoTracking().FirstAsync(s => s.Id == session.Id);
        Assert.Equal(SlotStatus.Available, slot.Status);
        Assert.Equal(ReservationStatus.Completed, reservation.Status);
        Assert.NotNull(closed.ExitTime);
        Assert.Contains(data.SlotId, slots.Broadcasts);
    }

    [Fact]
    public async Task CheckOut_within_the_grace_period_is_free()
    {
        var data = await TestData.CreateAsync();
        var session = await AddSessionAsync(data, minutesAgo: 10);
        var service = CreateService(data, new FakeSlotService());

        var result = await service.CheckOutAsync(session.Id, PaymentMethod.Card);

        Assert.True(result.Success);
        var invoice = await data.Db.Invoices.AsNoTracking().FirstAsync(i => i.Id == result.Value);
        Assert.Equal(0, invoice.BilledHours);
        Assert.Equal(0m, invoice.Total);
    }

    [Fact]
    public async Task CheckOut_twice_fails_the_second_time()
    {
        var data = await TestData.CreateAsync();
        var session = await AddSessionAsync(data, minutesAgo: 30);
        var service = CreateService(data, new FakeSlotService());

        Assert.True((await service.CheckOutAsync(session.Id, PaymentMethod.Cash)).Success);
        var second = await service.CheckOutAsync(session.Id, PaymentMethod.Cash);

        Assert.False(second.Success);
        Assert.Equal("This session is already closed.", second.Error);
    }

    [Fact]
    public async Task Search_finds_open_reservations_by_plate()
    {
        var data = await TestData.CreateAsync();
        await data.AddReservationAsync(ReservationStatus.Active, 10);
        var service = CreateService(data, new FakeSlotService());

        var found = await service.SearchAsync("PLATE1");
        var none = await service.SearchAsync("NOPE");

        Assert.Single(found);
        Assert.Empty(none);
    }
}
