using System.ComponentModel.DataAnnotations;
using ParkIQ.Api.Models;

namespace ParkIQ.Api.DTOs;

public record ProcessPaymentRequest(
    [Required] int BookingId,
    [Required] PaymentMethod Method);

public record PaymentResponse(
    int Id,
    string TransactionId,
    int BookingId,
    string BookingReference,
    PaymentMethod Method,
    decimal Amount,
    PaymentStatus Status,
    DateTime CreatedAt);
