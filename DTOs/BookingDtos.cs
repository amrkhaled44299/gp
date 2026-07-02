using System.ComponentModel.DataAnnotations;
using ParkIQ.Api.Models;

namespace ParkIQ.Api.DTOs;

public record CreateBookingRequest(
    [Required] string FullName,
    [Required] string CarPlate,
    [Required] string VehicleType,
    [Required] string ParkingZone,
    string? SlotCode,
    [Required] DateOnly Date,
    [Required] TimeOnly ArrivalTime,
    [Range(1, 24)] int DurationHours,
    string? SpecialRequests);

public record BookingResponse(
    int Id,
    string Reference,
    string FullName,
    string CarPlate,
    string VehicleType,
    string ParkingZone,
    string? SlotCode,
    DateOnly Date,
    TimeOnly ArrivalTime,
    int DurationHours,
    decimal Subtotal,
    decimal ServiceFee,
    decimal Total,
    BookingStatus Status);

public record PaymentSummaryResponse(
    int BookingId,
    string Reference,
    string SlotDisplay,
    int DurationHours,
    string DateTimeDisplay,
    string VehicleDisplay,
    decimal HourlyRate,
    decimal Subtotal,
    decimal ServiceFee,
    decimal Total);
