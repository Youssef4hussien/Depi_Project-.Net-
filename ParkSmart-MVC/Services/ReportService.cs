using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record RevenuePointDto(DateTime Date, decimal Total, int Invoices);
public record HourPointDto(int Hour, int Sessions);

public record ReportDto(
    DateTime From, DateTime To, int? GarageId,
    decimal TotalRevenue, int InvoiceCount, decimal AverageInvoice,
    int ActiveReservations, double OccupancyPercent, int TotalSpots,
    int CompletedReservations, int CancelledReservations, int ExpiredReservations,
    List<RevenuePointDto> RevenueByDay, List<HourPointDto> PeakHours);

public interface IReportService
{
    /// <summary>Dates are local dates (inclusive). garageId = null means all garages.</summary>
    Task<ReportDto> GetReportAsync(DateTime fromLocal, DateTime toLocal, int? garageId);
}

public class ReportService : IReportService
{
    private readonly ApplicationDbContext _db;

    public ReportService(ApplicationDbContext db) => _db = db;

    public async Task<ReportDto> GetReportAsync(DateTime fromLocal, DateTime toLocal, int? garageId)
    {
        var tz = TimeZoneInfo.Local;
        var fromDay = fromLocal.Date;
        var toDay = toLocal.Date;
        if (toDay < fromDay) (fromDay, toDay) = (toDay, fromDay);

        // Local midnight -> UTC (GetUtcOffset is safe even around daylight saving changes)
        var fromUtc = DateTime.SpecifyKind(fromDay - tz.GetUtcOffset(fromDay), DateTimeKind.Utc);
        var toLocalEnd = toDay.AddDays(1);
        var toUtc = DateTime.SpecifyKind(toLocalEnd - tz.GetUtcOffset(toLocalEnd), DateTimeKind.Utc);

        DateTime ToLocal(DateTime utc) =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), tz);

        // ---- Revenue ----
        var invoiceQuery = _db.Invoices.AsNoTracking()
            .Where(i => i.PaidAt != null && i.PaidAt >= fromUtc && i.PaidAt < toUtc);
        if (garageId.HasValue)
            invoiceQuery = invoiceQuery.Where(i => i.Session.Reservation.Slot.Section.Floor.GarageId == garageId.Value);

        var invoices = await invoiceQuery.Select(i => new { i.PaidAt, i.Total }).ToListAsync();

        var perDay = invoices
            .GroupBy(i => ToLocal(i.PaidAt!.Value).Date)
            .ToDictionary(g => g.Key, g => new { Total = g.Sum(x => x.Total), Count = g.Count() });

        var revenueByDay = new List<RevenuePointDto>();
        for (var day = fromDay; day <= toDay; day = day.AddDays(1))
        {
            perDay.TryGetValue(day, out var point);
            revenueByDay.Add(new RevenuePointDto(day, point?.Total ?? 0m, point?.Count ?? 0));
        }

        var totalRevenue = invoices.Sum(i => i.Total);
        var invoiceCount = invoices.Count;

        // ---- Peak hours (when sessions start) ----
        var sessionQuery = _db.ParkingSessions.AsNoTracking()
            .Where(s => s.EntryTime >= fromUtc && s.EntryTime < toUtc);
        if (garageId.HasValue)
            sessionQuery = sessionQuery.Where(s => s.Reservation.Slot.Section.Floor.GarageId == garageId.Value);

        var entryTimes = await sessionQuery.Select(s => s.EntryTime).ToListAsync();
        var hourCounts = entryTimes.GroupBy(t => ToLocal(t).Hour).ToDictionary(g => g.Key, g => g.Count());
        var peakHours = Enumerable.Range(0, 24)
            .Select(h => new HourPointDto(h, hourCounts.TryGetValue(h, out var c) ? c : 0))
            .ToList();

        // ---- Reservation outcomes in the period ----
        var reservationQuery = _db.Reservations.AsNoTracking()
            .Where(r => r.ReservedAt >= fromUtc && r.ReservedAt < toUtc);
        if (garageId.HasValue)
            reservationQuery = reservationQuery.Where(r => r.Slot.Section.Floor.GarageId == garageId.Value);

        var outcomes = await reservationQuery
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int OutcomeCount(ReservationStatus s) => outcomes.FirstOrDefault(o => o.Status == s)?.Count ?? 0;

        // ---- Right now: active reservations and occupancy ----
        var activeQuery = _db.Reservations.AsNoTracking().Where(r => r.Status == ReservationStatus.Active);
        if (garageId.HasValue)
            activeQuery = activeQuery.Where(r => r.Slot.Section.Floor.GarageId == garageId.Value);
        var activeReservations = await activeQuery.CountAsync();

        var slotQuery = _db.ParkingSlots.AsNoTracking().AsQueryable();
        if (garageId.HasValue)
            slotQuery = slotQuery.Where(s => s.Section.Floor.GarageId == garageId.Value);

        var statusCounts = await slotQuery
            .GroupBy(s => s.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        int SlotCount(SlotStatus s) => statusCounts.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var totalSpots = statusCounts.Sum(x => x.Count);
        var inService = totalSpots - SlotCount(SlotStatus.OutOfService);
        var busy = SlotCount(SlotStatus.Reserved) + SlotCount(SlotStatus.Occupied);
        var occupancy = inService > 0 ? Math.Round(100.0 * busy / inService, 1) : 0.0;

        return new ReportDto(
            fromDay, toDay, garageId,
            totalRevenue, invoiceCount, invoiceCount > 0 ? Math.Round(totalRevenue / invoiceCount, 2) : 0m,
            activeReservations, occupancy, totalSpots,
            OutcomeCount(ReservationStatus.Completed),
            OutcomeCount(ReservationStatus.Cancelled),
            OutcomeCount(ReservationStatus.Expired),
            revenueByDay, peakHours);
    }
}
