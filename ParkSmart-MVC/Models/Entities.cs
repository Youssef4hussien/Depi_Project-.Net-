using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace ParkSmart_MVC.Models;

public class ApplicationUser : IdentityUser
{
    [MaxLength(100)] public string FullName { get; set; } = "";
}

public class Garage
{
    public int Id { get; set; }
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [MaxLength(250)] public string? Address { get; set; }
    [MaxLength(100)] public string? City { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Floor> Floors { get; set; } = new();
    public List<PricingRule> PricingRules { get; set; } = new();
}

public class Floor
{
    public int Id { get; set; }
    public int GarageId { get; set; }
    public Garage Garage { get; set; } = null!;
    public int FloorNumber { get; set; }
    [MaxLength(50)] public string Name { get; set; } = "";
    public List<Section> Sections { get; set; } = new();
}

public class Section
{
    public int Id { get; set; }
    public int FloorId { get; set; }
    public Floor Floor { get; set; } = null!;
    [Required, MaxLength(20)] public string Name { get; set; } = "";
    public List<ParkingSlot> Slots { get; set; } = new();
}

public class ParkingSlot
{
    public int Id { get; set; }
    public int SectionId { get; set; }
    public Section Section { get; set; } = null!;
    [Required, MaxLength(20)] public string SlotNumber { get; set; } = "";
    public SlotType SlotType { get; set; }
    public SlotStatus Status { get; set; } = SlotStatus.Available;
    [Timestamp] public byte[] RowVersion { get; set; } = null!;
}

public class PricingRule
{
    public int Id { get; set; }
    public int GarageId { get; set; }
    public Garage Garage { get; set; } = null!;
    public SlotType SlotType { get; set; }
    public decimal HourlyRate { get; set; }
    public int GraceMinutes { get; set; } = 15;
    public decimal PenaltyPerHour { get; set; }
}

public class Vehicle
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    [Required, MaxLength(20)] public string PlateNumber { get; set; } = "";
    [MaxLength(50)] public string? Model { get; set; }
    [MaxLength(30)] public string? Color { get; set; }
}

public class Reservation
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public ApplicationUser User { get; set; } = null!;
    public int SlotId { get; set; }
    public ParkingSlot Slot { get; set; } = null!;
    public int VehicleId { get; set; }
    public Vehicle Vehicle { get; set; } = null!;
    public DateTime ReservedAt { get; set; } = DateTime.UtcNow;
    public DateTime ExpiresAt { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public ParkingSession? Session { get; set; }
}

public class ParkingSession
{
    public int Id { get; set; }
    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;
    public DateTime EntryTime { get; set; }
    public DateTime? ExitTime { get; set; }
    public Invoice? Invoice { get; set; }
}

public class Invoice
{
    public int Id { get; set; }
    public int SessionId { get; set; }
    public ParkingSession Session { get; set; } = null!;
    public int BilledHours { get; set; }
    public decimal Amount { get; set; }
    public decimal Penalty { get; set; }
    public decimal Total { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public DateTime? PaidAt { get; set; }
}
