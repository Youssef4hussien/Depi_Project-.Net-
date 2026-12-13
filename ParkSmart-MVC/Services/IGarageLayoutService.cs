using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public interface IGarageLayoutService
{
    Task<Garage?> GetGarageWithLayoutAsync(int garageId);

    // Floors
    Task<FloorFormViewModel?> GetFloorForCreateAsync(int garageId);
    Task<FloorFormViewModel?> GetFloorForEditAsync(int floorId);
    Task<ServiceResult> CreateFloorAsync(FloorFormViewModel model);
    Task<ServiceResult> UpdateFloorAsync(int floorId, FloorFormViewModel model);
    Task<ServiceResult> DeleteFloorAsync(int floorId);

    // Sections
    Task<SectionFormViewModel?> GetSectionForCreateAsync(int floorId);
    Task<SectionFormViewModel?> GetSectionForEditAsync(int sectionId);
    Task<ServiceResult> CreateSectionAsync(SectionFormViewModel model);
    Task<ServiceResult> UpdateSectionAsync(int sectionId, SectionFormViewModel model);
    Task<ServiceResult> DeleteSectionAsync(int sectionId);

    // Spots
    Task<SlotFormViewModel?> GetSlotForCreateAsync(int sectionId);
    Task<SlotFormViewModel?> GetSlotForEditAsync(int slotId);
    Task<BulkSlotsViewModel?> GetBulkForSectionAsync(int sectionId);
    Task<ServiceResult> CreateSlotAsync(SlotFormViewModel model);
    Task<ServiceResult> CreateSlotsBulkAsync(BulkSlotsViewModel model);
    Task<ServiceResult> UpdateSlotAsync(int slotId, SlotFormViewModel model);
    Task<ServiceResult> ToggleOutOfServiceAsync(int slotId);
    Task<ServiceResult> DeleteSlotAsync(int slotId);
}
