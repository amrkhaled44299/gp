using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkIQ.Api.Data;
using ParkIQ.Api.DTOs;
using ParkIQ.Api.Models;
using ParkIQ.Api.Services;
using System.Security.Claims;

namespace ParkIQ.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentsController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Process(ProcessPaymentRequest request)
    {
        var userId = GetUserId();
        var booking = await db.Bookings
            .Include(b => b.Payment)
            .FirstOrDefaultAsync(b => b.Id == request.BookingId && b.UserId == userId);

        if (booking is null)
            return NotFound(new { message = "Booking not found." });

        if (booking.Payment?.Status == PaymentStatus.Completed)
            return BadRequest(new { message = "This booking is already paid." });

        var amount = BookingPricing.Total(booking);
        var user = await db.Users.FindAsync(userId);
        if (user is null) return Unauthorized();

        if (request.Method == PaymentMethod.Wallet && user.WalletBalance < amount)
            return BadRequest(new { message = "Insufficient wallet balance." });

        if (booking.Payment is not null)
            db.Payments.Remove(booking.Payment);

        var payment = new Payment
        {
            TransactionId = BookingPricing.GenerateTransactionId(),
            BookingId = booking.Id,
            UserId = userId,
            Method = request.Method,
            Amount = amount,
            Status = PaymentStatus.Completed
        };

        if (request.Method == PaymentMethod.Wallet)
            user.WalletBalance -= amount;

        booking.Status = BookingStatus.Paid;
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        return Ok(new PaymentResponse(
            payment.Id,
            payment.TransactionId,
            booking.Id,
            booking.Reference,
            payment.Method,
            payment.Amount,
            payment.Status,
            payment.CreatedAt));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<PaymentResponse>>> Mine()
    {
        var userId = GetUserId();
        var payments = await db.Payments
            .Include(p => p.Booking)
            .Where(p => p.UserId == userId)
            .OrderByDescending(p => p.CreatedAt)
            .ToListAsync();

        return Ok(payments.Select(p => new PaymentResponse(
            p.Id, p.TransactionId, p.BookingId, p.Booking.Reference,
            p.Method, p.Amount, p.Status, p.CreatedAt)));
    }

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
