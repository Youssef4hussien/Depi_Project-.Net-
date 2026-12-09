using Microsoft.AspNetCore.SignalR;

namespace ParkSmart_MVC.Hubs;

public class ParkingHub : Hub
{
    public async Task NotifySlotChanged(int slotId, string newStatus)
    {
        await Clients.All.SendAsync("SlotUpdated", slotId, newStatus);
    }
}