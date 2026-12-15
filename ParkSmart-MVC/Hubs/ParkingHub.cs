using Microsoft.AspNetCore.SignalR;

namespace ParkSmart_MVC.Hubs;

/// <summary>
/// Clients join the group of the garage they are watching.
/// The server pushes "SlotStatusChanged" and "CountersUpdated" to that group.
/// </summary>
public class ParkingHub : Hub
{
    public static string GroupName(int garageId) => $"garage-{garageId}";

    public Task JoinGarage(int garageId) =>
        Groups.AddToGroupAsync(Context.ConnectionId, GroupName(garageId));

    public Task LeaveGarage(int garageId) =>
        Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(garageId));
}
