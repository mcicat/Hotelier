using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Utils;
using Microsoft.Extensions.Logging;

namespace Hotelier.Core.Services;

public class InMemoryRoomOccupancyService : IRoomOccupancyService
{
    private readonly Dictionary<string, TravelGroup> _groups = [];
    private readonly Dictionary<string, RoomState> _rooms = [];
    private readonly ILogger<InMemoryRoomOccupancyService> _logger;
    private readonly ValidationRulesCollection _validationRulesCollection;

    public InMemoryRoomOccupancyService(ILogger<InMemoryRoomOccupancyService> logger, ValidationRulesCollection validationRulesCollection)
    {
        _logger = logger;
        _validationRulesCollection = validationRulesCollection;
        _logger.LogInformation("InMemoryRoomOccupancyService initialized with {RoomCount} rooms and {GroupCount} groups.", _rooms.Count, _groups.Count);
    }

    public void SeedWithDummyData()
    {
        if (_groups.Count > 0 || _rooms.Count > 0)
        {
            return;
        }

        var seedGroups = SeedGroups();
        foreach (var kvp in seedGroups)
        {
            _groups[kvp.Key] = kvp.Value;
        }

        var rooms = SeedRooms();
        foreach (var kvp in rooms)
        {
            _rooms[kvp.Key] = kvp.Value;
        }
    }

    public IEnumerable<RoomOccupancy> GetOccupiedRooms(DateOnly date)
    {
        var result = _rooms.Values
            .Select(ToRoomOccupancy)
            .Where(occupancy => occupancy.HasValue && occupancy.Value.ArrivalDate == date)
            .Select(occupancy => occupancy.Value);

        _logger.LogInformation("Retrieved {Count} occupied rooms for {Date}.", result.Count(), date);
        return result;
    }

    public IEnumerable<RoomView> GetAllRooms()
    {
        return _rooms.Values
            .Select(ToRoomView)
            .ToList();
    }

    public IEnumerable<RoomView> GetAvailableRooms()
    {
        return _rooms.Values
            .Where(r => r.GroupId is null && r.Occupants.Count == 0)
            .Select(ToRoomView)
            .ToList();
    }

    public IEnumerable<RoomOccupancy> GetRoomsByGroup(string groupId)
    {
        if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
        {
            _logger.LogWarning("GetRoomsByGroup called with invalid group id: {GroupId}.", groupId);
            return Enumerable.Empty<RoomOccupancy>();
        }

        var result = _rooms.Values
            .Where(room => string.Equals(room.GroupId, groupId, StringComparison.OrdinalIgnoreCase))
            .Select(ToRoomOccupancy)
            .Where(occupancy => occupancy.HasValue)
            .Select(occupancy => occupancy.Value)
            .ToList();

        _logger.LogInformation("Retrieved {Count} rooms for group {GroupId}.", result.Count, groupId);
        return result;
    }

    public IEnumerable<TravelGroup> GetAllGroups() => _groups.Values.ToList();

    public Option<RoomOccupancy> GetRoom(string roomCode)
    {
        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(roomCode))
        {
            _logger.LogWarning("GetRoom called with invalid room code: {RoomCode}.", roomCode);
            return Option.None<RoomOccupancy>();
        }

        var room = _rooms.TryGetValue(roomCode, out var state)
            ? ToRoomOccupancy(state)
            : Option.None<RoomOccupancy>();

        if (room.HasValue)
        {
            _logger.LogInformation("Room {RoomCode} retrieved successfully.", roomCode);
        }
        else
        {
            _logger.LogWarning("Room {RoomCode} not found.", roomCode);
        }

        return room;
    }

    public AssignGroupToRoomResult AssignGroupToRoom(string roomCode, string groupId)
    {
        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(roomCode))
        {
            _logger.LogWarning("AssignGroupToRoom failed due to invalid room code: {RoomCode}.", roomCode);
            return new AssignGroupToRoomResult(false, "Room codes must be 4 digits and numeric only.", Option.None<RoomView>());
        }

        if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
        {
            _logger.LogWarning("AssignGroupToRoom failed due to invalid group id: {GroupId}.", groupId);
            return new AssignGroupToRoomResult(false, "Group IDs must be 6 characters, not start with 0 and contain up to 2 letters.", Option.None<RoomView>());
        }

        if (!_rooms.TryGetValue(roomCode, out var room))
        {
            _logger.LogWarning("AssignGroupToRoom failed: room {RoomCode} not found.", roomCode);
            return new AssignGroupToRoomResult(false, $"Room {roomCode} was not found.", Option.None<RoomView>());
        }

        if (!_groups.TryGetValue(groupId, out var group))
        {
            _logger.LogWarning("AssignGroupToRoom failed: group {GroupId} not found.", groupId);
            return new AssignGroupToRoomResult(false, $"Group {groupId} does not exist.", Option.None<RoomView>());
        }

        if (room.GroupId is not null || room.Occupants.Count > 0)
        {
            _logger.LogWarning("AssignGroupToRoom failed: room {RoomCode} already assigned.", roomCode);
            return new AssignGroupToRoomResult(false, "Room is already assigned.", Option.None<RoomView>());
        }

        room.AssignGroup(group.GroupId);
        AssignGroupTravellers(room, group, room.BedCount);

        _logger.LogInformation("Assigned group {GroupId} to room {RoomCode}.", groupId, roomCode);
        return new AssignGroupToRoomResult(true, null, Option<RoomView>.Some(ToRoomView(room)));
    }

    public MoveGroupResult MoveGroup(MoveGroupRequest request)
    {
        if (request is null)
        {
            _logger.LogWarning("MoveGroup called with null request.");
            return new MoveGroupResult(false, "Move request was empty.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        _logger.LogInformation("Attempting to move group {GroupId} from {FromRoom} to {ToRoom}.", request.GroupId, request.FromRoomCode, request.ToRoomCode);

        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.FromRoomCode) || !_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.ToRoomCode))
        {
            _logger.LogWarning("MoveGroup failed due to invalid room codes: {FromRoom} or {ToRoom}.", request.FromRoomCode, request.ToRoomCode);
            return new MoveGroupResult(false, "Room codes must be 4 digits and numeric only.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(request.GroupId))
        {
            _logger.LogWarning("MoveGroup failed due to invalid group id: {GroupId}.", request.GroupId);
            return new MoveGroupResult(false, "Group IDs must be 6 characters, not start with 0 and contain up to 2 letters.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_rooms.TryGetValue(request.FromRoomCode, out var fromRoom))
        {
            _logger.LogWarning("MoveGroup failed: source room {FromRoom} not found.", request.FromRoomCode);
            return new MoveGroupResult(false, $"Room {request.FromRoomCode} was not found.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_rooms.TryGetValue(request.ToRoomCode, out var toRoom))
        {
            _logger.LogWarning("MoveGroup failed: destination room {ToRoom} not found.", request.ToRoomCode);
            return new MoveGroupResult(false, $"Room {request.ToRoomCode} was not found.", ToRoomOccupancy(fromRoom), Option.None<RoomOccupancy>());
        }

        if (!string.Equals(fromRoom.GroupId, request.GroupId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("MoveGroup failed: group {GroupId} not assigned to room {FromRoom}.", request.GroupId, request.FromRoomCode);
            return new MoveGroupResult(false, $"Group {request.GroupId} is not assigned to room {request.FromRoomCode}.", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        if (toRoom.GroupId is not null || toRoom.Occupants.Count > 0)
        {
            _logger.LogWarning("MoveGroup failed: destination room {ToRoom} already occupied.", request.ToRoomCode);
            return new MoveGroupResult(false, "Destination room is already occupied.", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        if (fromRoom.Occupants.Count > toRoom.BedCount)
        {
            _logger.LogWarning("MoveGroup failed: destination room {ToRoom} has insufficient beds ({Beds}) for group of {Count}.", request.ToRoomCode, toRoom.BedCount, fromRoom.Occupants.Count);
            return new MoveGroupResult(false, $"Destination room has only {toRoom.BedCount} bed(s), but group has {fromRoom.Occupants.Count} traveller(s).", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        var travellersToMove = fromRoom.Occupants.ToList();
        fromRoom.Occupants.Clear();
        fromRoom.ClearGroup();

        toRoom.AssignGroup(request.GroupId);
        foreach (var traveller in travellersToMove)
        {
            toRoom.Occupants.Add(traveller);
        }

        _logger.LogInformation("Group {GroupId} moved from {FromRoom} to {ToRoom}.", request.GroupId, request.FromRoomCode, request.ToRoomCode);

        return new MoveGroupResult(true, null, ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
    }

    public AddGroupResult AddGroup(TravelGroup group)
    {
        if (group is null)
        {
            _logger.LogWarning("AddGroup called with null group.");
            return new AddGroupResult(false, "Group was empty.", Option.None<TravelGroup>());
        }

        var groupId = group.GroupId?.Trim();
        if (string.IsNullOrWhiteSpace(groupId) || !_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
        {
            _logger.LogWarning("AddGroup failed due to invalid group id: {GroupId}.", group.GroupId);
            return new AddGroupResult(false, "Group IDs must be 6 characters, not start with 0 and contain up to 2 letters.", Option.None<TravelGroup>());
        }

        if (_groups.ContainsKey(groupId))
        {
            _logger.LogWarning("AddGroup failed: group {GroupId} already exists.", groupId);
            return new AddGroupResult(false, $"Group {groupId} already exists.", Option.None<TravelGroup>());
        }

        var travellers = (group.Travellers ?? Array.Empty<Traveller>())
            .Where(t => !string.IsNullOrWhiteSpace(t.Surname) && !string.IsNullOrWhiteSpace(t.FirstName))
            .Select(t => new Traveller(t.Surname.Trim(), t.FirstName.Trim(), t.DateOfBirth, groupId))
            .ToList();

        var storedGroup = new TravelGroup(groupId, group.ArrivalDate, travellers);
        _groups[groupId] = storedGroup;

        _logger.LogInformation("Group {GroupId} added with {TravellerCount} travellers.", groupId, travellers.Count);
        return new AddGroupResult(true, null, Option<TravelGroup>.Some(storedGroup));
    }

    public AddRoomResult AddRoom(AddRoomRequest request)
    {
        if (request is null)
        {
            _logger.LogWarning("AddRoom called with null request.");
            return new AddRoomResult(false, "Room details were empty.", Option.None<RoomOccupancy>());
        }

        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.RoomCode))
        {
            _logger.LogWarning("AddRoom failed due to invalid room code: {RoomCode}.", request.RoomCode);
            return new AddRoomResult(false, "Room codes must be 4 digits and numeric only.", Option.None<RoomOccupancy>());
        }

        if (request.BedCount <= 0)
        {
            _logger.LogWarning("AddRoom failed due to invalid bed count for room {RoomCode}.", request.RoomCode);
            return new AddRoomResult(false, "Bed count must be at least 1.", Option.None<RoomOccupancy>());
        }

        if (_rooms.ContainsKey(request.RoomCode))
        {
            _logger.LogWarning("AddRoom failed: room {RoomCode} already exists.", request.RoomCode);
            return new AddRoomResult(false, $"Room {request.RoomCode} already exists.", Option.None<RoomOccupancy>());
        }

        RoomState roomState;
        if (!string.IsNullOrWhiteSpace(request.GroupId))
        {
            var groupId = request.GroupId.Trim();
            if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
            {
                _logger.LogWarning("AddRoom failed due to invalid group id {GroupId} for room {RoomCode}.", groupId, request.RoomCode);
                return new AddRoomResult(false, "Assigned group ID is invalid.", Option.None<RoomOccupancy>());
            }

            if (!_groups.TryGetValue(groupId, out var group))
            {
                _logger.LogWarning("AddRoom failed: group {GroupId} not found for room {RoomCode}.", groupId, request.RoomCode);
                return new AddRoomResult(false, $"Group {groupId} does not exist.", Option.None<RoomOccupancy>());
            }

            roomState = new RoomState(request.RoomCode.Trim(), request.BedCount, groupId);
            AssignGroupTravellers(roomState, group, request.BedCount);
        }
        else
        {
            roomState = new RoomState(request.RoomCode.Trim(), request.BedCount, null);
        }

        _rooms[roomState.RoomCode] = roomState;

        var occupancy = ToRoomOccupancy(roomState);
        _logger.LogInformation("Room {RoomCode} added with {Beds} beds.", roomState.RoomCode, roomState.BedCount);
        return new AddRoomResult(true, null, occupancy);
    }

    private Option<RoomOccupancy> ToRoomOccupancy(RoomState state)
    {
        if (state.GroupId is null || state.Occupants.Count == 0)
        {
            return Option.None<RoomOccupancy>();
        }

        if (!_groups.TryGetValue(state.GroupId, out var group))
        {
            return Option.None<RoomOccupancy>();
        }

        return Option<RoomOccupancy>.Some(new RoomOccupancy(state.RoomCode, state.BedCount, group.GroupId, group.ArrivalDate, state.Occupants.ToList()));
    }

    private RoomView ToRoomView(RoomState state)
    {
        TravelGroup? group = null;
        if (state.GroupId is not null)
        {
            _groups.TryGetValue(state.GroupId, out group);
        }

        return new RoomView(state.RoomCode, state.BedCount, group?.GroupId, group?.ArrivalDate, state.Occupants.ToList());
    }

    private Dictionary<string, TravelGroup> SeedGroups()
    {
        var today = DateOnly.FromDateTime(DateTime.Today);
        var tomorrow = today.AddDays(1);

        var alpineAdventurers = new TravelGroup("A12345", today, new List<Traveller>
        {
            new("Miller", "Anna", new DateOnly(1990, 5, 12), "A12345"),
            new("Miller", "Jon", new DateOnly(2012, 3, 1), "A12345")
        });

        var cityBreakers = new TravelGroup("C1D234", today, new List<Traveller>
        {
            new("Turner", "Maya", new DateOnly(1986, 11, 23), "C1D234"),
            new("Turner", "Leo", new DateOnly(1984, 4, 6), "C1D234"),
            new("Turner", "Noah", new DateOnly(2015, 7, 18), "C1D234")
        });

        var weekendFriends = new TravelGroup("B98765", tomorrow, new List<Traveller>
        {
            new("Khan", "Aisha", new DateOnly(1992, 9, 3), "B98765"),
            new("Nguyen", "Tuan", new DateOnly(1991, 2, 14), "B98765")
        });

        var weekendFriends2 = new TravelGroup("B98777", tomorrow, new List<Traveller>
        {
            new("Khan", "Tuan", new DateOnly(1992, 9, 3), "B98777"),
            new("Nguyen", "Aisha", new DateOnly(1991, 2, 14), "B98777")
        });

        return new Dictionary<string, TravelGroup>(StringComparer.OrdinalIgnoreCase)
        {
            { alpineAdventurers.GroupId, alpineAdventurers },
            { cityBreakers.GroupId, cityBreakers },
            { weekendFriends.GroupId, weekendFriends },
            { weekendFriends2.GroupId, weekendFriends2 }
        };
    }

    private Dictionary<string, RoomState> SeedRooms()
    {
        var rooms = new Dictionary<string, RoomState>(StringComparer.OrdinalIgnoreCase)
        {
            { "0101", new RoomState("0101", 2, "A12345") },
            { "0102", new RoomState("0102", 3, "C1D234") },
            { "0201", new RoomState("0201", 2, "B98765") },
            { "0202", new RoomState("0202", 1, null) }
        };

        AssignGroupTravellers(rooms["0101"], _groups["A12345"], 2);
        AssignGroupTravellers(rooms["0102"], _groups["C1D234"], 3);
        AssignGroupTravellers(rooms["0201"], _groups["B98765"], 2);

        return rooms;
    }

    private void AssignGroupTravellers(RoomState room, TravelGroup group, int count)
    {
        foreach (var traveller in group.Travellers.Take(Math.Min(count, room.BedCount)))
        {
            room.AssignGroup(group.GroupId);
            room.Occupants.Add(traveller);
        }
    }

    private class RoomState
    {
        public RoomState(string roomCode, int bedCount, string? groupId)
        {
            RoomCode = roomCode;
            BedCount = bedCount;
            GroupId = groupId;
            Occupants = new List<Traveller>();
        }

        public string RoomCode { get; }
        public int BedCount { get; }
        public string? GroupId { get; private set; }
        public List<Traveller> Occupants { get; }

        public void AssignGroup(string groupId)
        {
            GroupId = groupId;
        }

        public void ClearGroup()
        {
            GroupId = null;
        }
    }
}
