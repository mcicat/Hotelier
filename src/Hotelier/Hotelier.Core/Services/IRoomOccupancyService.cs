using Hotelier.Core.Contracts;
using Hotelier.Core.Models;

namespace Hotelier.Core.Services;

public interface IRoomOccupancyService
{
    public IEnumerable<RoomOccupancy> GetOccupiedRooms(DateOnly date);
    public IEnumerable<RoomOccupancy> GetRoomsByGroup(string groupId);
    public RoomOccupancy? GetRoom(string roomCode);
    public MoveTravellerResult MoveTraveller(MoveTravellerRequest request);
}
