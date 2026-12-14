using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public interface IReservationService
{
    Task<ReserveViewModel?> GetReserveFormAsync(int slotId, string userId);
    Task<ServiceResult> ReserveAsync(string userId, int slotId, int vehicleId);
    Task<ServiceResult> CancelAsync(string userId, int reservationId);
    Task<List<ReservationItemViewModel>> GetMyReservationsAsync(string userId);

    /// <summary>Expires every active reservation whose time is over. Returns how many were expired.</summary>
    Task<int> ExpireOverdueAsync();
}
