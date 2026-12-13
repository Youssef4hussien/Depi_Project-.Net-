# ParkSmart-MVC.Tests

Unit tests for the backend rules (xUnit + EF Core InMemory).

| File | Covers |
|---|---|
| FeeCalculatorTests | Fee: grace period, started hours, rates |
| PricingServiceTests | Rule lookup by garage and spot type |
| ReservationServiceTests | Reserve, limit, cancel, expiry |
| SessionServiceTests | Check-in, check-out, invoice, search |

Run:

    dotnet test

Not covered here: the double-booking protection (RowVersion). The in-memory database does not generate row versions,
so test that one manually with two browsers or against SQL Server.
