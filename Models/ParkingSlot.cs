namespace ParkIQ.Api.Models;

public enum SlotType
{
    Regular,
    EV,
    Handicapped,
    VIP
}

public enum SlotStatus
{
    Available,
    Occupied,
    Reserved,
    Maintenance
}

public class ParkingSlot
{
    public int Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Zone { get; set; } = string.Empty;
    public string Floor { get; set; } = string.Empty;
    public SlotStatus Status { get; set; } = SlotStatus.Available;
    public SlotType Type { get; set; } = SlotType.Regular;
}
