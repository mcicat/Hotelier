namespace Hotelier.Core.Models;

public record RoomOccupancy(string RoomCode, int BedCount, string GroupId, DateOnly ArrivalDate, IReadOnlyCollection<Traveller> Travellers)
{
    public int OccupiedBeds => Travellers.Count;
    public bool IsUnderOccupied => OccupiedBeds < BedCount;
    public int AvailableBeds => BedCount - OccupiedBeds;
}
