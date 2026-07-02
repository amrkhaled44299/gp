namespace ParkIQ.Api.Models;

public enum BookingStatus
{
    Pending,
    Confirmed,
    Paid,
    Cancelled
}

public class Booking
{
    public int Id { get; set; }
    public string Reference { get; set; } = string.Empty;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public string FullName { get; set; } = string.Empty;
    public string CarPlate { get; set; } = string.Empty;
    public string VehicleType { get; set; } = string.Empty;
    public string ParkingZone { get; set; } = string.Empty;
    public string? SlotCode { get; set; }
    public DateOnly Date { get; set; }
    public TimeOnly ArrivalTime { get; set; }
    public int DurationHours { get; set; }
    public string? SpecialRequests { get; set; }
    public decimal HourlyRate { get; set; } = 2.5m;
    public decimal ServiceFee { get; set; } = 0.5m;
    public BookingStatus Status { get; set; } = BookingStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Payment? Payment { get; set; }
}
