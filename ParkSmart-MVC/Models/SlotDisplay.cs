namespace ParkSmart_MVC.Models;

/// <summary>Text labels and CSS class names for spots, so every page shows them the same way.</summary>
public static class SlotDisplay
{
    public static string Label(SlotStatus status) => status switch
    {
        SlotStatus.Available => "Available",
        SlotStatus.Reserved => "Reserved",
        SlotStatus.Occupied => "Occupied",
        SlotStatus.OutOfService => "Out of service",
        _ => status.ToString()
    };

    // Matches ps-spot.available / reserved / occupied / outofservice in site.css
    public static string Css(SlotStatus status) => status.ToString().ToLowerInvariant();

    public static string TypeLabel(SlotType type) => type switch
    {
        SlotType.Disabled => "Disabled",
        SlotType.Electric => "Electric",
        SlotType.VIP => "VIP",
        _ => "Regular"
    };
}
