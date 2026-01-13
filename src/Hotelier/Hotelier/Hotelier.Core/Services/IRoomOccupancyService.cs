using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Utils;

namespace Hotelier.Core.Services;

public interface IRoomOccupancyService
{
    public IEnumerable<RoomOccupancy> GetOccupiedRooms(DateOnly date);
    public IEnumerable<RoomView> GetAllRooms();
    public IEnumerable<RoomView> GetAvailableRooms();
    public IEnumerable<RoomOccupancy> GetRoomsByGroup(string groupId);
    public IEnumerable<TravelGroup> GetAllGroups();
    public Option<RoomOccupancy> GetRoom(string roomCode);
    public MoveTravellerResult MoveTraveller(MoveTravellerRequest request);
    public AddGroupResult AddGroup(TravelGroup group);
    public AddRoomResult AddRoom(AddRoomRequest request);
    public AssignGroupToRoomResult AssignGroupToRoom(string roomCode, string groupId);
}
