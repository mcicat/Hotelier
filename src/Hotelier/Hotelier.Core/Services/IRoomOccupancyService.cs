using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Services;

public interface IRoomOccupancyService
{
    public IEnumerable<RoomOccupancy> GetOccupiedRooms(DateOnly date);
    public IEnumerable<RoomOccupancy> GetRoomsByGroup(string groupId);
    public Option<RoomOccupancy> GetRoom(string roomCode);
    public MoveTravellerResult MoveTraveller(MoveTravellerRequest request);
}
