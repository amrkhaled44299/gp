using ParkIQ.Api.Models;

namespace ParkIQ.Api.Services;

public static class BookingPricing
{
    public const decimal DefaultHourlyRate = 2.5m;
    public const decimal DefaultServiceFee = 0.5m;

    public static decimal Subtotal(Booking booking) =>
        booking.HourlyRate * booking.DurationHours;

    public static decimal Total(Booking booking) =>
        Subtotal(booking) + booking.ServiceFee;

    public static string GenerateReference() =>
        $"PKQ-{Random.Shared.Next(10000, 99999)}";

    public static string GenerateTransactionId() =>
        $"TXN-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(100000, 999999)}";
}
