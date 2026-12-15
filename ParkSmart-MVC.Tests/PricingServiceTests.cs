using ParkSmart_MVC.Services;

namespace ParkSmart_MVC.Tests;

public class PricingServiceTests
{
    [Fact]
    public async Task Calculate_uses_the_rule_of_the_spots_garage_and_type()
    {
        var data = await TestData.CreateAsync();
        var service = new PricingService(data.Db);
        var entry = DateTime.UtcNow.AddMinutes(-70);

        var fee = await service.CalculateAsync(data.SlotId, entry, DateTime.UtcNow);

        Assert.Equal(2, fee.BilledHours);
        Assert.Equal(40m, fee.Amount);
    }

    [Fact]
    public async Task Calculate_for_an_unknown_spot_throws()
    {
        var data = await TestData.CreateAsync();
        var service = new PricingService(data.Db);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            service.CalculateAsync(9999, DateTime.UtcNow.AddHours(-1), DateTime.UtcNow));
    }
}
