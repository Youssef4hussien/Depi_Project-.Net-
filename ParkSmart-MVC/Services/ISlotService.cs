using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Services;

public record SlotBoardItemDto(
    int SlotId,
    string SlotNumber,
    SlotType SlotType,
    SlotStatus Status,
    int SectionId,
    string SectionName,
    int FloorId,
    string FloorName,
    int FloorNumber,
    int GarageId,
    string GarageName,
    string? PlateNumber,
    DateTime? EntryTime
);

public record ActiveSessionItemDto(
    int SessionId,
    int ReservationId,
    int SlotId,
    string SlotNumber,
    SlotType SlotType,
    string SectionName,
    string FloorName,
    string GarageName,
    string PlateNumber,
    DateTime EntryTime
);

public record SlotActionResult(bool Success, string Message, ParkingSlot? Slot = null, ParkingSession? Session = null);

public interface ISlotService
{
    Task<List<Garage>> GetGaragesAsync();
    Task<List<SlotBoardItemDto>> GetBoardSlotsAsync(int? garageId = null, int? floorId = null, SlotStatus? status = null);
    Task<List<ActiveSessionItemDto>> GetActiveSessionsAsync(int? garageId = null, string? plateSearch = null);
    Task<List<ParkingSlot>> GetAvailableSlotsForEntryAsync(int? garageId = null, SlotType? slotType = null);
    Task<SlotActionResult> CheckInSlotAsync(int slotId, string plateNumber, string? userId = null);
    Task<SlotActionResult> CheckOutSlotAsync(int slotId, PaymentMethod paymentMethod = PaymentMethod.Cash);
    Task<SlotActionResult> ChangeSlotStatusAsync(int slotId, SlotStatus newStatus);
}