# Phase 2: driver flow (vehicles, garages, live board, reservations)

Copy these files over the project (same folders).

| Area | Files |
|---|---|
| Services | Services/VehicleService.cs, Services/GarageQueryService.cs |
| View models | Models/ViewModels/ViewModels.cs |
| Controllers | GaragesController, DashboardController, VehicleController, ReservationController |
| Views | Views/Vehicle, Views/Garages, Views/Dashboard, Views/Reservation, Views/Shared/_Alerts and _SlotTile, Views/_ViewImports.cshtml |
| JavaScript | wwwroot/js/live-board.js, wwwroot/js/countdown.js |
| Styles | wwwroot/css/site.css (full file, includes the earlier styles) |
| Wiring | Program.cs (two new services) |

Routes: /Garages, /Garages/Map/1, /Dashboard/Board, /Vehicle, /Reservation/My, /Reservation/Create?slotId=3
