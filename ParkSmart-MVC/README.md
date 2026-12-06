# ParkSmart-MVC

Smart Parking Reservation System. ASP.NET Core MVC (.NET 9), SQL Server (LocalDB), Entity Framework Core, ASP.NET Core Identity, SignalR.

## Current status
- Database model (Garages, Floors, Sections, Slots, Pricing, Vehicles, Reservations, Sessions, Invoices)
- Identity with 3 roles: Admin, Attendant, Customer
- Register (new accounts become Customer) and Login pages
- Shared layout with a role-based sidebar and topbar
- Seed data: roles, 3 demo accounts, and a demo garage (24 spots)

## Requirements
- .NET 9 SDK (`dotnet --list-sdks`)
- SQL Server LocalDB (comes with Visual Studio) or SQL Server Express
- Internet connection (Bootstrap, jQuery and the Inter font load from CDNs)

## Run
```powershell
dotnet restore
dotnet run
```
Open the https address printed in the console.

## First migration (Yousef only, once)
The first run works without a migration (the database is created automatically).
Before the team starts adding tables, create the real migration and commit it:

```powershell
dotnet ef database drop --force
dotnet ef migrations add InitialCreate
dotnet run
git add .
git commit -m "Add InitialCreate migration"
```
After that, nobody else should create migrations. Teammates just run:

```powershell
git pull origin main
dotnet run
```
If a teammate already ran the project before the migration was committed, they must run
`dotnet ef database drop --force` once, then `dotnet run`.

## Demo accounts (development only)
| Role | Email | Password |
|---|---|---|
| Admin | admin@parksmart.com | Admin@123 |
| Attendant | gate@parksmart.com | Gate@123 |
| Customer | customer@parksmart.com | Customer@123 |

Change or remove these before any real deployment.

## Sidebar links and controller names
Each link points to a controller that a teammate will add. Use these exact names.

| Role | Link | Controller / Action |
|---|---|---|
| Admin | Garages | Garage / Index |
| Admin | Pricing rules | Pricing / Index |
| Admin | Reports | Reports / Index |
| Admin | Staff and access | Staff / Index |
| Attendant | Entry and exit | Session / Index |
| Driver | Garages | Garages / Index |
| Driver | My reservations | Reservation / My |
| Driver | My vehicles | Vehicle / Index |
| Driver | My invoices | Invoice / My |
| Everyone | Live board | Dashboard / Board |

Links return 404 until the matching controller exists. That is expected.

## Rules for the team
- Work on your own branch and open a Pull Request into `main`.
- `git pull origin main` every morning.
- Only Yousef creates EF migrations.
- Do not add EF packages with other versions (keep all on 9.0.x).
