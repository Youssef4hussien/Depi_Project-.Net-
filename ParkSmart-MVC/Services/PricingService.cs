using ParkSmart_MVC.Data;

namespace ParkSmart_MVC.Services;

public record FeeResult(int BilledHours, decimal Amount);

/// <summary>Pure fee logic (no database), so it is easy to unit test.</summary>
public static class FeeCalculator
{
    /// <summary>
    /// Stay within the grace period is free. Otherwise every started hour is billed as a full hour.
    /// Examples (rate 20, grace 15): 10 min = 0, 50 min = 20, 70 min = 40, 180 min = 60.
    /// </summary>
    public static FeeResult Calculate(DateTime entryUtc, DateTime exitUtc, decimal hourlyRate, int graceMinutes)
    {
        var minutes = (exitUtc - entryUtc).TotalMinutes;
        if (minutes <= graceMinutes)
            return new FeeResult(0, 0m);

        var hours = (int)Math.Ceiling(minutes / 60.0);
        return new FeeResult(hours, hours * hourlyRate);
    }
}

public interface IPricingService
{
    /// <summary>Calculates the fee using the pricing rule of the spot's garage and spot type.</summary>
    /// <exception cref="InvalidOperationException">When the spot or its pricing rule does not exist.</exception>
    Task<FeeResult> CalculateAsync(int slotId, DateTime entryUtc, DateTime exitUtc);
}

public class PricingService : IPricingService
{
    private readonly ApplicationDbContext _db;

    public PricingService(ApplicationDbContext db) => _db = db;

    public async Task<FeeResult> CalculateAsync(int slotId, DateTime entryUtc, DateTime exitUtc)
    {
        var info = await _db.ParkingSlots.AsNoTracking()
            .Where(s => s.Id == slotId)
            .Select(s => new { s.SlotType, GarageId = s.Section.Floor.GarageId })
            .FirstOrDefaultAsync();

        if (info == null)
            throw new InvalidOperationException("Spot not found.");

        var rule = await _db.PricingRules.AsNoTracking()
            .FirstOrDefaultAsync(r => r.GarageId == info.GarageId && r.SlotType == info.SlotType);

        if (rule == null)
            throw new InvalidOperationException($"No pricing rule for {info.SlotType} spots in this garage.");

        return FeeCalculator.Calculate(entryUtc, exitUtc, rule.HourlyRate, rule.GraceMinutes);
    }
}
