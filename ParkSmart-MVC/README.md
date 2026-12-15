# ParkSmart

**Smart Parking Reservation System** — a web application that lets drivers reserve parking spots in advance and see live availability, while garage staff record vehicles entering and leaving and fees are calculated automatically.

ITC Graduation Project 2026 / 2027.

## Features

**Drivers**
- Register, log in, and manage vehicles
- Browse garages and a live map of floors, sections and spots
- Reserve a spot with a countdown timer (default hold time: 15 minutes)
- Reservations expire automatically if the driver does not arrive
- View reservations and invoices

**Attendants**
- Search by plate number or reservation number
- Check vehicles in and out; the fee and invoice are created at check-out

**Admins**
- Manage garages, floors, sections and spots (add, edit, delete, out of service)
- Set hourly rates, grace period and penalty per spot type
- Reports: revenue, occupancy, peak hours, reservation outcomes
- Create and remove attendant accounts

**Everyone**
- A public live display board that updates without refreshing the page (SignalR)

## Technologies

ASP.NET Core MVC (.NET 9) · SQL Server (LocalDB) · Entity Framework Core · ASP.NET Core Identity · SignalR · Bootstrap 5 · xUnit

## How the fee is calculated

- A stay within the grace period (default 15 minutes) is free.
- Otherwise every started hour is billed as a full hour at the rate of the spot type.
- Example (rate 20, grace 15): 10 min = 0, 50 min = 20, 70 min = 40, 180 min = 60.

## Run it

Requirements: .NET 9 SDK, SQL Server LocalDB (installed with Visual Studio) and an internet connection (Bootstrap, jQuery and fonts load from CDNs).

```powershell
git clone https://github.com/Youssef4hussien/Depi_Project-.Net-.git
cd Depi_Project-.Net-/ParkSmart-MVC
dotnet run
```

The database is created and seeded automatically on first run. Open the address printed in the console.

## Demo accounts

| Role | Email | Password |
|---|---|---|
| Admin | admin@parksmart.com | Admin@123 |
| Attendant | gate@parksmart.com | Gate@123 |
| Customer | customer@parksmart.com | Customer@123 |

These accounts are for demonstration only. Change or remove them before any real deployment.

## Tests

```powershell
dotnet test ParkSmart-MVC.Tests
```

Covers the fee calculation, pricing rules, reservation rules (limit, availability, cancel, expiry) and check-in / check-out.

## Project structure

```
ParkSmart-MVC/
├── Controllers/            MVC controllers
├── Models/                 Entities, enums, view models
├── Data/                   DbContext and seed data
├── Services/               Business logic (reservations, sessions, pricing, reports...)
├── Hubs/                   SignalR hub
├── BackgroundServices/     Expires old reservations
├── Views/ and wwwroot/     Pages, styles and scripts
ParkSmart-MVC.Tests/        Unit tests
ParkSmart-Docs/             SRS, UML diagrams, documentation
```

## Team

- Yousef Hussein (Team Leader)
- Ammar
- Kamel
- Mohamed Khaled
- Mostafa Amin

Supervisor: Dr. Mohamed Saaed