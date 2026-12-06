using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ParkSmart_MVC.Models;

namespace ParkSmart_MVC.Data;

public static class SeedData
{
    public static async Task InitializeAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var roles = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

        // Use migrations when they exist. The fallback lets the project run
        // before the first migration is created (see README).
        if (db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        // Roles
        foreach (var role in new[] { "Admin", "Attendant", "Customer" })
            if (!await roles.RoleExistsAsync(role))
                await roles.CreateAsync(new IdentityRole(role));

        // Demo users (development only: change or remove before any real deployment)
        await CreateUser(users, "admin@parksmart.com", "Admin@123", "Admin User", "Admin");
        await CreateUser(users, "gate@parksmart.com", "Gate@123", "Gate Attendant", "Attendant");
        await CreateUser(users, "customer@parksmart.com", "Customer@123", "Demo Customer", "Customer");

        // Demo garage
        if (await db.Garages.AnyAsync()) return;

        var garage = new Garage { Name = "City Center Garage", Address = "Downtown", City = "Cairo" };

        for (int f = 1; f <= 2; f++)
        {
            var floor = new Floor { FloorNumber = f, Name = $"Floor {f}" };
            var section = new Section { Name = f == 1 ? "A" : "B" };

            for (int i = 1; i <= 12; i++)
            {
                section.Slots.Add(new ParkingSlot
                {
                    SlotNumber = $"{section.Name}-{i:00}",
                    SlotType = i == 1 ? SlotType.Disabled
                             : i == 2 ? SlotType.Electric
                             : i == 12 ? SlotType.VIP
                             : SlotType.Regular,
                    Status = SlotStatus.Available
                });
            }

            floor.Sections.Add(section);
            garage.Floors.Add(floor);
        }

        garage.PricingRules.AddRange(new[]
        {
            new PricingRule { SlotType = SlotType.Regular,  HourlyRate = 20, GraceMinutes = 15, PenaltyPerHour = 10 },
            new PricingRule { SlotType = SlotType.Disabled, HourlyRate = 10, GraceMinutes = 15, PenaltyPerHour = 10 },
            new PricingRule { SlotType = SlotType.Electric, HourlyRate = 30, GraceMinutes = 15, PenaltyPerHour = 15 },
            new PricingRule { SlotType = SlotType.VIP,      HourlyRate = 40, GraceMinutes = 15, PenaltyPerHour = 20 },
        });

        db.Garages.Add(garage);
        await db.SaveChangesAsync();
    }

    private static async Task CreateUser(UserManager<ApplicationUser> users,
        string email, string password, string fullName, string role)
    {
        if (await users.FindByEmailAsync(email) != null) return;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName
        };

        var result = await users.CreateAsync(user, password);
        if (result.Succeeded)
            await users.AddToRoleAsync(user, role);
    }
}
