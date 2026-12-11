using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record SlotDto(
    int Id, string SlotNumber, SlotType SlotType, SlotStatus Status,
    int SectionId, string SectionName, int FloorNumber, string FloorName);

public record FloorSummaryDto(int FloorNumber, int Available, int Reserved, int Occupied, int OutOfService);

public record GarageSummaryDto(
    int GarageId, string GarageName,
    int Available, int Reserved, int Occupied, int OutOfService,
    List<FloorSummaryDto> Floors);

public record ReservationDto(
    int Id, string SlotNumber, string GarageName, string FloorName, string PlateNumber,
    ReservationStatus Status, DateTime ReservedAt, DateTime ExpiresAt)
{
    /// <summary>ExpiresAt marked as UTC, so JavaScript parses it correctly for the countdown.</summary>
    public DateTime ExpiresAtUtc => DateTime.SpecifyKind(ExpiresAt, DateTimeKind.Utc);

    public int SecondsRemaining => Status == ReservationStatus.Active
        ? Math.Max(0, (int)(ExpiresAtUtc - DateTime.UtcNow).TotalSeconds)
        : 0;
}

public record ReservationLookupDto(
    int ReservationId, string PlateNumber, string DriverName, string SlotNumber,
    string GarageName, ReservationStatus Status, DateTime ExpiresAt, int? SessionId);
