namespace ParkSmart_MVC.Models;

public enum SlotType { Regular, Disabled, Electric, VIP }
public enum SlotStatus { Available, Reserved, Occupied, OutOfService }
public enum ReservationStatus { Active, CheckedIn, Completed, Cancelled, Expired }
public enum PaymentMethod { Cash, Card, Online }
