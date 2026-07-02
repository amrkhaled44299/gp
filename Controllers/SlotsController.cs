using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ParkIQ.Api.Data;
using ParkIQ.Api.DTOs;

namespace ParkIQ.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SlotsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<SlotResponse>>> GetSlots([FromQuery] string floor = "Level B1")
    {
        var slots = await db.ParkingSlots
            .Where(s => s.Floor == floor)
            .OrderBy(s => s.Code)
            .ToListAsync();

        return Ok(slots.Select(s => new SlotResponse(s.Id, s.Code, s.Zone, s.Floor, s.Status, s.Type)));
    }

    [HttpGet("stats")]
    public async Task<ActionResult<SlotStatsResponse>> GetStats()
    {
        var total = await db.ParkingSlots.CountAsync();
        var available = await db.ParkingSlots.CountAsync(s => s.Status == Models.SlotStatus.Available);
        var occupied = await db.ParkingSlots.CountAsync(s => s.Status == Models.SlotStatus.Occupied);
        var reserved = await db.ParkingSlots.CountAsync(s => s.Status == Models.SlotStatus.Reserved);

        return Ok(new SlotStatsResponse(total, available, occupied, reserved));
    }
}
