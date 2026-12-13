namespace ParkSmart_MVC.Models.ViewModels;

public class GarageCardViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public int TotalSlots { get; set; }
    public int AvailableSlots { get; set; }
}

public class SlotCellViewModel
{
    public int Id { get; set; }
    public string SlotNumber { get; set; } = string.Empty;
    public SlotType SlotType { get; set; }
    public SlotStatus Status { get; set; }
}

public class SectionMapViewModel
{
    public string Name { get; set; } = string.Empty;
    public List<SlotCellViewModel> Slots { get; set; } = new();
}

public class FloorMapViewModel
{
    public int FloorNumber { get; set; }
    public string Name { get; set; } = string.Empty;
    public List<SectionMapViewModel> Sections { get; set; } = new();
}

public class GarageMapViewModel
{
    public int GarageId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? City { get; set; }
    public SlotType? TypeFilter { get; set; }

    // Counts of the spots currently shown on the page
    public int Available { get; set; }
    public int Reserved { get; set; }
    public int Occupied { get; set; }
    public int OutOfService { get; set; }

    public List<FloorMapViewModel> Floors { get; set; } = new();
}
