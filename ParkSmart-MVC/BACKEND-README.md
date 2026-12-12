# Backend phase 1: core services

Added files (copy them over the project, same folders):

| File | Purpose |
|---|---|
| Services/Result.cs | Result / Result<T> returned by services |
| Services/ReservationOptions.cs | Hold time, expiry interval, reservation limit (from appsettings) |
| Services/Dtos.cs | Data shapes for the views and SignalR |
| Services/PricingService.cs | FeeCalculator (pure) + PricingService |
| Services/SlotService.cs | Slots list, summary counters, out of service, SignalR broadcast |
| Services/ReservationService.cs | Reserve, cancel, my reservations, expire |
| Services/SessionService.cs | Search, check-in, check-out + invoice |
| Hubs/ParkingHub.cs | SignalR hub (JoinGarage / LeaveGarage) |
| BackgroundServices/ReservationExpiryService.cs | Runs the expiry every 30 s |
| Controllers/DevController.cs + Views/Dev/Live.cshtml | TEMPORARY test harness (delete before submission) |
| Program.cs, appsettings.json | Updated (services, hub, Reservation settings) |

## Rule for every status change
Change the spot inside the same SaveChanges as the reservation / session,
then call `ISlotService.BroadcastAsync(slotId)` AFTER saving.
