using ParkSmart_MVC.Data;
using ParkSmart_MVC.Models;
using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

public class PricingRuleService : IPricingRuleService
{
    private readonly ApplicationDbContext _db;

    public PricingRuleService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<GarageOption>> GetGarageOptionsAsync()
    {
        return await _db.Garages
            .AsNoTracking()
            .OrderBy(g => g.Name)
            .Select(g => new GarageOption { Id = g.Id, Name = g.Name })
            .ToListAsync();
    }

    public async Task<PricingPageViewModel?> GetPageAsync(int garageId)
    {
        var garage = await _db.Garages
            .Include(g => g.PricingRules)
            .FirstOrDefaultAsync(g => g.Id == garageId);

        if (garage == null)
            return null;

        // Older garages may be missing some rules. Fill the gaps so the page always shows 4 rows.
        var added = false;
        foreach (var type in Enum.GetValues<SlotType>())
        {
            if (garage.PricingRules.All(r => r.SlotType != type))
            {
                garage.PricingRules.Add(DefaultRule(type));
                added = true;
            }
        }
        if (added)
            await _db.SaveChangesAsync();

        return new PricingPageViewModel
        {
            GarageId = garage.Id,
            GarageName = garage.Name,
            Rules = garage.PricingRules
                .OrderBy(r => r.SlotType)
                .Select(r => new PricingRuleRowViewModel
                {
                    Id = r.Id,
                    SlotType = r.SlotType,
                    HourlyRate = r.HourlyRate,
                    GraceMinutes = r.GraceMinutes,
                    PenaltyPerHour = r.PenaltyPerHour
                })
                .ToList()
        };
    }

    public async Task<ServiceResult> SaveAsync(PricingPageViewModel model)
    {
        var rules = await _db.PricingRules
            .Where(r => r.GarageId == model.GarageId)
            .ToListAsync();

        if (rules.Count == 0)
            return ServiceResult.Fail("Garage or pricing rules not found.");

        foreach (var row in model.Rules)
        {
            // Only touch rules that really belong to this garage.
            var rule = rules.FirstOrDefault(r => r.Id == row.Id);
            if (rule == null)
                continue;

            rule.HourlyRate = row.HourlyRate;
            rule.GraceMinutes = row.GraceMinutes;
            rule.PenaltyPerHour = row.PenaltyPerHour;
        }

        await _db.SaveChangesAsync();
        return ServiceResult.Ok(model.GarageId, "Pricing rules were saved.");
    }

    private static PricingRule DefaultRule(SlotType type) => type switch
    {
        SlotType.Disabled => new PricingRule { SlotType = type, HourlyRate = 10, GraceMinutes = 15, PenaltyPerHour = 10 },
        SlotType.Electric => new PricingRule { SlotType = type, HourlyRate = 30, GraceMinutes = 15, PenaltyPerHour = 15 },
        SlotType.VIP      => new PricingRule { SlotType = type, HourlyRate = 40, GraceMinutes = 15, PenaltyPerHour = 20 },
        _                 => new PricingRule { SlotType = type, HourlyRate = 20, GraceMinutes = 15, PenaltyPerHour = 10 },
    };
}
