using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record InvoiceListItemDto(
    int Id, string SlotNumber, string GarageName,
    DateTime EntryTime, DateTime? ExitTime, int BilledHours, decimal Total, DateTime? PaidAt)
{
    public DateTime EntryTimeLocal => DateTime.SpecifyKind(EntryTime, DateTimeKind.Utc).ToLocalTime();
}

public record InvoiceDto(
    int Id, int SessionId, string SlotNumber, string GarageName, string FloorName,
    string PlateNumber, string DriverName,
    DateTime EntryTime, DateTime? ExitTime,
    int BilledHours, decimal Amount, decimal Penalty, decimal Total,
    PaymentMethod PaymentMethod, DateTime? PaidAt)
{
    public decimal HourlyRate => BilledHours > 0 ? Amount / BilledHours : 0m;

    public DateTime EntryTimeLocal => DateTime.SpecifyKind(EntryTime, DateTimeKind.Utc).ToLocalTime();

    public DateTime? ExitTimeLocal => ExitTime.HasValue
        ? DateTime.SpecifyKind(ExitTime.Value, DateTimeKind.Utc).ToLocalTime()
        : (DateTime?)null;

    public DateTime? PaidAtLocal => PaidAt.HasValue
        ? DateTime.SpecifyKind(PaidAt.Value, DateTimeKind.Utc).ToLocalTime()
        : (DateTime?)null;

    public TimeSpan Duration => (ExitTime ?? EntryTime) - EntryTime;
}

public interface IInvoiceService
{
    Task<List<InvoiceListItemDto>> GetUserInvoicesAsync(string userId);

    /// <summary>
    /// Returns the invoice. Pass a userId to restrict it to that driver's own invoices,
    /// or null for staff (attendant / admin) who can see any invoice.
    /// </summary>
    Task<InvoiceDto?> GetInvoiceAsync(int invoiceId, string? userId);
}

public class InvoiceService : IInvoiceService
{
    private readonly ApplicationDbContext _db;

    public InvoiceService(ApplicationDbContext db) => _db = db;

    public Task<List<InvoiceListItemDto>> GetUserInvoicesAsync(string userId) =>
        _db.Invoices.AsNoTracking()
            .Where(i => i.Session.Reservation.UserId == userId)
            .OrderByDescending(i => i.Id)
            .Select(i => new InvoiceListItemDto(
                i.Id,
                i.Session.Reservation.Slot.SlotNumber,
                i.Session.Reservation.Slot.Section.Floor.Garage.Name,
                i.Session.EntryTime,
                i.Session.ExitTime,
                i.BilledHours,
                i.Total,
                i.PaidAt))
            .ToListAsync();

    public Task<InvoiceDto?> GetInvoiceAsync(int invoiceId, string? userId) =>
        _db.Invoices.AsNoTracking()
            .Where(i => i.Id == invoiceId &&
                        (userId == null || i.Session.Reservation.UserId == userId))
            .Select(i => new InvoiceDto(
                i.Id,
                i.SessionId,
                i.Session.Reservation.Slot.SlotNumber,
                i.Session.Reservation.Slot.Section.Floor.Garage.Name,
                i.Session.Reservation.Slot.Section.Floor.Name,
                i.Session.Reservation.Vehicle.PlateNumber,
                i.Session.Reservation.User.FullName,
                i.Session.EntryTime,
                i.Session.ExitTime,
                i.BilledHours,
                i.Amount,
                i.Penalty,
                i.Total,
                i.PaymentMethod,
                i.PaidAt))
            .FirstOrDefaultAsync();
}
