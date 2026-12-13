using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Tests;

public class FeeCalculatorTests
{
    private static readonly DateTime Entry = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    // Rate 20 per hour, grace period 15 minutes
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(10, 0, 0)]      // inside the grace period
    [InlineData(15, 0, 0)]      // exactly the grace period
    [InlineData(16, 1, 20)]     // just over: first hour
    [InlineData(50, 1, 20)]
    [InlineData(60, 1, 20)]     // exactly one hour
    [InlineData(61, 2, 40)]     // started the second hour
    [InlineData(70, 2, 40)]
    [InlineData(180, 3, 60)]    // exactly three hours
    [InlineData(181, 4, 80)]
    public void Calculate_bills_every_started_hour(int minutes, int expectedHours, int expectedAmount)
    {
        var fee = FeeCalculator.Calculate(Entry, Entry.AddMinutes(minutes), 20m, 15);

        Assert.Equal(expectedHours, fee.BilledHours);
        Assert.Equal(expectedAmount, fee.Amount);
    }

    [Fact]
    public void Calculate_exit_before_entry_is_free()
    {
        var fee = FeeCalculator.Calculate(Entry, Entry.AddMinutes(-30), 20m, 15);

        Assert.Equal(0, fee.BilledHours);
        Assert.Equal(0m, fee.Amount);
    }

    [Fact]
    public void Calculate_without_grace_period_bills_from_the_first_minute()
    {
        var fee = FeeCalculator.Calculate(Entry, Entry.AddMinutes(1), 20m, 0);

        Assert.Equal(1, fee.BilledHours);
        Assert.Equal(20m, fee.Amount);
    }

    [Fact]
    public void Calculate_uses_the_hourly_rate()
    {
        var fee = FeeCalculator.Calculate(Entry, Entry.AddMinutes(100), 45.5m, 15);

        Assert.Equal(2, fee.BilledHours);
        Assert.Equal(91m, fee.Amount);
    }
}
