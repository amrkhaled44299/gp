using ParkIQ.Api.Models;

namespace ParkIQ.Api.DTOs;

public record SlotResponse(
    int Id,
    string Code,
    string Zone,
    string Floor,
    SlotStatus Status,
    SlotType Type);

public record SlotStatsResponse(
    int TotalSlots,
    int Available,
    int Occupied,
    int Reserved);
