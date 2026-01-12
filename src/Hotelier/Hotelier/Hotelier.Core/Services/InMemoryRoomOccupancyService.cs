using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Utils;
using Microsoft.Extensions.Logging;

namespace Hotelier.Core.Services;

public class InMemoryRoomOccupancyService : IRoomOccupancyService
{
    private readonly Dictionary<string, TravelGroup> _groups;
    private readonly Dictionary<string, RoomState> _rooms;
    private readonly ILogger<InMemoryRoomOccupancyService> _logger;
    private readonly ValidationRulesCollection _validationRulesCollection;

    public InMemoryRoomOccupancyService(ILogger<InMemoryRoomOccupancyService> logger, ValidationRulesCollection validationRulesCollection)
    {
        _logger = logger;
        _validationRulesCollection = validationRulesCollection;

        _groups = SeedGroups();
        _rooms = SeedRooms();
        _logger.LogInformation("InMemoryRoomOccupancyService initialized with {RoomCount} rooms and {GroupCount} groups.", _rooms.Count, _groups.Count);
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

    public MoveTravellerResult MoveTraveller(MoveTravellerRequest request)
    {
        if (request is null)
        {
            _logger.LogWarning("MoveTraveller called with null request.");
            return new MoveTravellerResult(false, "Move request was empty.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        _logger.LogInformation("Attempting to move traveller {Surname}, {FirstName} from {FromRoom} to {ToRoom}.", request.Surname, request.FirstName, request.FromRoomCode, request.ToRoomCode);

        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.FromRoomCode) || !_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.ToRoomCode))
        {
            _logger.LogWarning("MoveTraveller failed due to invalid room codes: {FromRoom} or {ToRoom}.", request.FromRoomCode, request.ToRoomCode);
            return new MoveTravellerResult(false, "Room codes must be 4 digits and numeric only.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_rooms.TryGetValue(request.FromRoomCode, out var fromRoom))
        {
            _logger.LogWarning("MoveTraveller failed: source room {FromRoom} not found.", request.FromRoomCode);
            return new MoveTravellerResult(false, $"Room {request.FromRoomCode} was not found.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_rooms.TryGetValue(request.ToRoomCode, out var toRoom))
        {
            _logger.LogWarning("MoveTraveller failed: destination room {ToRoom} not found.", request.ToRoomCode);
            return new MoveTravellerResult(false, $"Room {request.ToRoomCode} was not found.", ToRoomOccupancy(fromRoom), Option.None<RoomOccupancy>());
        }

        var traveller = fromRoom.Occupants.FirstOrDefault(t =>
            string.Equals(t.Surname, request.Surname, StringComparison.OrdinalIgnoreCase)
            && string.Equals(t.FirstName, request.FirstName, StringComparison.OrdinalIgnoreCase)
            && t.DateOfBirth == request.DateOfBirth);

        if (traveller is null)
        {
            _logger.LogWarning("MoveTraveller failed: traveller not found in room {FromRoom}.", request.FromRoomCode);
            return new MoveTravellerResult(false, "Traveller was not found in the source room.", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        if (toRoom.Occupants.Count >= toRoom.BedCount)
        {
            _logger.LogWarning("MoveTraveller failed: destination room {ToRoom} full.", request.ToRoomCode);
            return new MoveTravellerResult(false, "Destination room has no remaining beds.", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        if (toRoom.GroupId is not null && !string.Equals(toRoom.GroupId, traveller.GroupId, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning("MoveTraveller failed: destination room {ToRoom} reserved for another group {GroupId}.", request.ToRoomCode, toRoom.GroupId);
            return new MoveTravellerResult(false, "Destination room is reserved for another travel group.", ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
        }

        fromRoom.Occupants.Remove(traveller);
        if (!fromRoom.Occupants.Any())
        {
            fromRoom.ClearGroup();
        }

        toRoom.AssignGroup(traveller.GroupId);
        toRoom.Occupants.Add(traveller);

        _logger.LogInformation("Traveller {Surname}, {FirstName} moved from {FromRoom} to {ToRoom}.", traveller.Surname, traveller.FirstName, request.FromRoomCode, request.ToRoomCode);

        return new MoveTravellerResult(true, null, ToRoomOccupancy(fromRoom), ToRoomOccupancy(toRoom));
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

        return new Dictionary<string, TravelGroup>(StringComparer.OrdinalIgnoreCase)
        {
            { alpineAdventurers.GroupId, alpineAdventurers },
            { cityBreakers.GroupId, cityBreakers },
            { weekendFriends.GroupId, weekendFriends }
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
