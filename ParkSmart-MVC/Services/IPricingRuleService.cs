using ParkSmart_MVC.Models.ViewModels;

namespace ParkSmart_MVC.Services;

/// <summary>
/// Admin screen for editing pricing rules. Fee calculation itself
/// (IPricingService) belongs to Mostafa Amin and only reads these rules.
/// </summary>
public interface IPricingRuleService
{
    Task<List<GarageOption>> GetGarageOptionsAsync();

    /// <summary>Rules of one garage. Creates any missing rule with default values first.</summary>
    Task<PricingPageViewModel?> GetPageAsync(int garageId);

    Task<ServiceResult> SaveAsync(PricingPageViewModel model);
}
