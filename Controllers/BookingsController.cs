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
public class BookingsController(AppDbContext db) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<BookingResponse>> Create(CreateBookingRequest request)
    {
        var userId = GetUserId();
        var user = await db.Users.FindAsync(userId);
        if (user is null) return Unauthorized();

        var booking = new Booking
        {
            Reference = BookingPricing.GenerateReference(),
            UserId = userId,
            FullName = request.FullName.Trim(),
            CarPlate = request.CarPlate.Trim().ToUpperInvariant(),
            VehicleType = request.VehicleType,
            ParkingZone = request.ParkingZone,
            SlotCode = string.IsNullOrWhiteSpace(request.SlotCode) ? null : request.SlotCode.Trim().ToUpperInvariant(),
            Date = request.Date,
            ArrivalTime = request.ArrivalTime,
            DurationHours = request.DurationHours,
            SpecialRequests = request.SpecialRequests,
            HourlyRate = BookingPricing.DefaultHourlyRate,
            ServiceFee = BookingPricing.DefaultServiceFee,
            Status = BookingStatus.Confirmed
        };

        db.Bookings.Add(booking);
        
        if (!string.IsNullOrWhiteSpace(booking.SlotCode))
        {
            var slot = await db.ParkingSlots.FirstOrDefaultAsync(s => s.Code == booking.SlotCode);
            if (slot != null)
            {
                slot.Status = SlotStatus.Reserved;
            }
        }
        
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(GetById), new { id = booking.Id }, MapBooking(booking));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BookingResponse>> GetById(int id)
    {
        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == GetUserId());
        if (booking is null) return NotFound();
        return Ok(MapBooking(booking));
    }

    [HttpGet("{id:int}/summary")]
    public async Task<ActionResult<PaymentSummaryResponse>> GetPaymentSummary(int id)
    {
        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == id && b.UserId == GetUserId());
        if (booking is null) return NotFound();

        var subtotal = BookingPricing.Subtotal(booking);
        var total = BookingPricing.Total(booking);
        var slot = booking.SlotCode ?? "TBD";
        var zone = booking.ParkingZone.Contains("Zone")
            ? booking.ParkingZone
            : $"{booking.ParkingZone}";

        return Ok(new PaymentSummaryResponse(
            booking.Id,
            booking.Reference,
            $"{slot} — {zone}",
            booking.DurationHours,
            $"{booking.Date:MMM dd} · {booking.ArrivalTime:hh:mm tt}",
            $"{booking.VehicleType} · {booking.CarPlate}",
            booking.HourlyRate,
            subtotal,
            booking.ServiceFee,
            total));
    }

    [HttpGet("mine")]
    public async Task<ActionResult<IEnumerable<BookingResponse>>> Mine()
    {
        var bookings = await db.Bookings
            .Where(b => b.UserId == GetUserId())
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync();

        return Ok(bookings.Select(MapBooking));
    }

    private static BookingResponse MapBooking(Booking b) =>
        new(b.Id, b.Reference, b.FullName, b.CarPlate, b.VehicleType, b.ParkingZone,
            b.SlotCode, b.Date, b.ArrivalTime, b.DurationHours,
            BookingPricing.Subtotal(b), b.ServiceFee, BookingPricing.Total(b), b.Status);

    private int GetUserId() =>
        int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
