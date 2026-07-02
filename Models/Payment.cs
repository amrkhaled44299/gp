namespace ParkIQ.Api.Models;

public enum PaymentMethod
{
    Card,
    ApplePay,
    Wallet,
    CashAtGate
}

public enum PaymentStatus
{
    Pending,
    Completed,
    Failed
}

public class Payment
{
    public int Id { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public int BookingId { get; set; }
    public Booking Booking { get; set; } = null!;
    public int UserId { get; set; }
    public User User { get; set; } = null!;
    public PaymentMethod Method { get; set; }
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
