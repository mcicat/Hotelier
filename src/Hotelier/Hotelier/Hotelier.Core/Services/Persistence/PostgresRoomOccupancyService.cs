using Dapper;
using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Utils;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Hotelier.Core.Services.Persistence;

public class PostgresRoomOccupancyService : IRoomOccupancyService
{
    private readonly string _connectionString;
    private readonly ILogger<PostgresRoomOccupancyService> _logger;
    private readonly ValidationRulesCollection _validationRulesCollection;

    public PostgresRoomOccupancyService(string connectionString,
                                        ILogger<PostgresRoomOccupancyService> logger,
                                        ValidationRulesCollection validationRulesCollection)
    {
        _connectionString = connectionString;
        _logger = logger;
        _validationRulesCollection = validationRulesCollection;
    }

    public IEnumerable<RoomOccupancy> GetOccupiedRooms(DateOnly date)
    {
        using var connection = new NpgsqlConnection(_connectionString);
        
        const string sql = @"
            SELECT 
                r.room_code, r.bed_count, r.group_id, g.arrival_date,
                t.id, t.surname, t.first_name, t.date_of_birth, t.group_id AS traveller_group_id
            FROM rooms r
            INNER JOIN travel_groups g ON r.group_id = g.group_id   
            INNER JOIN room_occupants ro ON r.room_code = ro.room_code
            INNER JOIN travellers t ON ro.traveller_id = t.id
            WHERE g.arrival_date = @Date
            ORDER BY r.room_code, t.surname, t.first_name";

        var roomDict = new Dictionary<string, (string RoomCode, int BedCount, string GroupId, DateOnly ArrivalDate, List<Traveller> Travellers)>();

        var results = connection.Query<RoomDto, TravellerDto, (RoomDto Room, TravellerDto Traveller)>(
            sql,
            (room, traveller) => (room, traveller),
            new { Date = date.ToDateTime(TimeOnly.MinValue) },
            splitOn: "id");

        foreach ((RoomDto room, TravellerDto traveller) in results)
        {
            if (string.IsNullOrEmpty(room.room_code))
                continue;
            if (!roomDict.TryGetValue(room.room_code, out var roomData))
            {
                roomData = (room.room_code, room.bed_count, room.group_id!, DateOnly.FromDateTime(room.arrival_date!.Value), new List<Traveller>());
                roomDict.Add(room.room_code, roomData);
            }

            roomData.Travellers.Add(new Traveller(
                traveller.surname!,
                traveller.first_name!,
                DateOnly.FromDateTime(traveller.date_of_birth),
                traveller.traveller_group_id!));
        }

        var occupancies = roomDict.Values
            .Select(r => new RoomOccupancy(r.RoomCode, r.BedCount, r.GroupId, r.ArrivalDate, r.Travellers))
            .ToList();

        _logger.LogInformation("Retrieved {Count} occupied rooms for {Date}.", occupancies.Count, date);
        return occupancies;
    }

    public IEnumerable<RoomView> GetAllRooms()
    {
        using var connection = new NpgsqlConnection(_connectionString);

        const string sql = @"
            SELECT 
                r.room_code, r.bed_count, r.group_id, g.arrival_date,
                t.id, t.surname, t.first_name, t.date_of_birth, t.group_id AS traveller_group_id
            FROM rooms r
            LEFT JOIN travel_groups g ON r.group_id = g.group_id
            LEFT JOIN room_occupants ro ON r.room_code = ro.room_code
            LEFT JOIN travellers t ON ro.traveller_id = t.id
            ORDER BY r.room_code, t.surname, t.first_name";

        var roomDict = new Dictionary<string, (string RoomCode, int BedCount, string? GroupId, DateOnly? ArrivalDate, List<Traveller> Travellers)>();

        var results = connection.Query<RoomDto, TravellerDto?, (RoomDto Room, TravellerDto? Traveller)>(
            sql,
            (room, traveller) => (room, traveller),
            splitOn: "id");

        foreach ((RoomDto room, TravellerDto? traveller) in results)
        {
            if (string.IsNullOrEmpty(room.room_code))
                continue;
            if (!roomDict.TryGetValue(room.room_code, out var roomData))
            {
                roomData = (
                    room.room_code, 
                    room.bed_count, 
                    room.group_id, 
                    room.arrival_date.HasValue ? DateOnly.FromDateTime(room.arrival_date.Value) : null,
                    new List<Traveller>());
                roomDict.Add(room.room_code, roomData);
            }

            if (traveller?.id != null)
            {
                roomData.Travellers.Add(new Traveller(
                    traveller.surname!,
                    traveller.first_name!,
                    DateOnly.FromDateTime(traveller.date_of_birth),
                    traveller.traveller_group_id!));
            }
        }

        return roomDict.Values
            .Select(r => new RoomView(r.RoomCode, r.BedCount, r.GroupId, r.ArrivalDate, r.Travellers))
            .ToList();
    }

    public IEnumerable<RoomView> GetAvailableRooms()
    {
        using var connection = new NpgsqlConnection(_connectionString);

        const string sql = @"
            SELECT room_code, bed_count
            FROM rooms
            WHERE group_id IS NULL
            AND room_code NOT IN (SELECT DISTINCT room_code FROM room_occupants)
            ORDER BY room_code";

        var rooms = connection.Query<RoomDto>(sql)
            .Where(r => !string.IsNullOrEmpty(r.room_code))
            .Select(r => new RoomView(r.room_code!, r.bed_count, null, null, Array.Empty<Traveller>()))
            .ToList();

        return rooms;
    }

    public IEnumerable<RoomOccupancy> GetRoomsByGroup(string groupId)
    {
        if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
        {
            _logger.LogWarning("GetRoomsByGroup called with invalid group id: {GroupId}.", groupId);
            return Enumerable.Empty<RoomOccupancy>();
        }

        using var connection = new NpgsqlConnection(_connectionString);

        const string sql = @"
            SELECT 
                r.room_code, r.bed_count, r.group_id, g.arrival_date,
                t.id, t.surname, t.first_name, t.date_of_birth, t.group_id AS traveller_group_id
            FROM rooms r
            INNER JOIN travel_groups g ON r.group_id = g.group_id
            INNER JOIN room_occupants ro ON r.room_code = ro.room_code
            INNER JOIN travellers t ON ro.traveller_id = t.id
            WHERE UPPER(r.group_id) = UPPER(@GroupId)
            ORDER BY r.room_code, t.surname, t.first_name";

        var roomDict = new Dictionary<string, (string RoomCode, int BedCount, string GroupId, DateOnly ArrivalDate, List<Traveller> Travellers)>();

        var results = connection.Query<RoomDto, TravellerDto, (RoomDto Room, TravellerDto Traveller)>(
            sql,
            (room, traveller) => (room, traveller),
            new { GroupId = groupId },
            splitOn: "id");

        foreach ((RoomDto room, TravellerDto traveller) in results)
        {
            if (string.IsNullOrEmpty(room.room_code))
                continue;
            if (!roomDict.TryGetValue(room.room_code, out var roomData))
            {
                roomData = (room.room_code, room.bed_count, room.group_id!, DateOnly.FromDateTime(room.arrival_date!.Value), new List<Traveller>());
                roomDict.Add(room.room_code, roomData);
            }

            roomData.Travellers.Add(new Traveller(
                traveller.surname!,
                traveller.first_name!,
                DateOnly.FromDateTime(traveller.date_of_birth),
                traveller.traveller_group_id!));
        }

        var occupancies = roomDict.Values
            .Select(r => new RoomOccupancy(r.RoomCode, r.BedCount, r.GroupId, r.ArrivalDate, r.Travellers))
            .ToList();

        _logger.LogInformation("Retrieved {Count} rooms for group {GroupId}.", occupancies.Count, groupId);
        return occupancies;
    }

    public IEnumerable<TravelGroup> GetAllGroups()
    {
        using var connection = new NpgsqlConnection(_connectionString);

        const string sql = @"
            SELECT 
                g.group_id, g.arrival_date,
                t.id, t.surname, t.first_name, t.date_of_birth, t.group_id AS traveller_group_id
            FROM travel_groups g
            LEFT JOIN travellers t ON g.group_id = t.group_id
            ORDER BY g.group_id, t.surname, t.first_name";

        var groupDict = new Dictionary<string, (string GroupId, DateOnly ArrivalDate, List<Traveller> Travellers)>();

        var results = connection.Query<GroupDto, TravellerDto?, (GroupDto Group, TravellerDto? Traveller)>(
            sql,
            (group, traveller) => (group, traveller),
            splitOn: "id");

        foreach ((GroupDto group, TravellerDto? traveller) in results)
        {
            if (!groupDict.TryGetValue(group.group_id, out var groupData))
            {
                groupData = (group.group_id, DateOnly.FromDateTime(group.arrival_date), new List<Traveller>());
                groupDict.Add(group.group_id, groupData);
            }

            if (traveller?.id != null)
            {
                groupData.Travellers.Add(new Traveller(
                    traveller.surname!,
                    traveller.first_name!,
                    DateOnly.FromDateTime(traveller.date_of_birth),
                    traveller.traveller_group_id!));
            }
        }

        return groupDict.Values
            .Select(g => new TravelGroup(g.GroupId, g.ArrivalDate, g.Travellers))
            .ToList();
    }

    public Option<RoomOccupancy> GetRoom(string roomCode)
    {
        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(roomCode))
        {
            _logger.LogWarning("GetRoom called with invalid room code: {RoomCode}.", roomCode);
            return Option.None<RoomOccupancy>();
        }

        using var connection = new NpgsqlConnection(_connectionString);

        const string sql = @"
            SELECT 
                r.room_code, r.bed_count, r.group_id, g.arrival_date,
                t.id, t.surname, t.first_name, t.date_of_birth, t.group_id AS traveller_group_id
            FROM rooms r
            LEFT JOIN travel_groups g ON r.group_id = g.group_id
            LEFT JOIN room_occupants ro ON r.room_code = ro.room_code
            LEFT JOIN travellers t ON ro.traveller_id = t.id
            WHERE UPPER(r.room_code) = UPPER(@RoomCode)
            ORDER BY t.surname, t.first_name";

        RoomOccupancy? roomOccupancy = null;
        var travellers = new List<Traveller>();

        var results = connection.Query<RoomDto, TravellerDto?, (RoomDto Room, TravellerDto? Traveller)>(
            sql,
            (room, traveller) => (room, traveller),
            new { RoomCode = roomCode },
            splitOn: "id");

        foreach ((RoomDto room, TravellerDto? traveller) in results)
        {
            if (roomOccupancy == null)
            {
                if (room.group_id == null || string.IsNullOrEmpty(room.room_code))
                {
                    _logger.LogWarning("Room {RoomCode} not found or is empty.", roomCode);
                    return Option.None<RoomOccupancy>();
                }

                roomOccupancy = new RoomOccupancy(
                    room.room_code!,
                    room.bed_count,
                    room.group_id,
                    DateOnly.FromDateTime(room.arrival_date!.Value),
                    travellers);
            }

            if (traveller?.id != null)
            {
                travellers.Add(new Traveller(
                    traveller.surname!,
                    traveller.first_name!,
                    DateOnly.FromDateTime(traveller.date_of_birth),
                    traveller.traveller_group_id!));
            }
        }

        if (roomOccupancy != null)
        {
            _logger.LogInformation("Room {RoomCode} retrieved successfully.", roomCode);
            return Option<RoomOccupancy>.Some(roomOccupancy);
        }

        _logger.LogWarning("Room {RoomCode} not found or is empty.", roomCode);
        return Option.None<RoomOccupancy>();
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

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var existingCount = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM travel_groups WHERE UPPER(group_id) = UPPER(@GroupId)",
                new { GroupId = groupId },
                transaction);

            if (existingCount > 0)
            {
                _logger.LogWarning("AddGroup failed: group {GroupId} already exists.", groupId);
                return new AddGroupResult(false, $"Group {groupId} already exists.", Option.None<TravelGroup>());
            }

            connection.Execute(
                "INSERT INTO travel_groups (group_id, arrival_date) VALUES (@GroupId, @ArrivalDate)",
                new { GroupId = groupId, ArrivalDate = group.ArrivalDate.ToDateTime(TimeOnly.MinValue) },
                transaction);

            var travellers = (group.Travellers ?? Array.Empty<Traveller>())
                .Where(t => !string.IsNullOrWhiteSpace(t.Surname) && !string.IsNullOrWhiteSpace(t.FirstName))
                .Select(t => new
                {
                    GroupId = groupId,
                    Surname = t.Surname.Trim(),
                    FirstName = t.FirstName.Trim(),
                    DateOfBirth = t.DateOfBirth.ToDateTime(TimeOnly.MinValue)
                })
                .ToList();

            if (travellers.Any())
            {
                connection.Execute(
                    @"INSERT INTO travellers (group_id, surname, first_name, date_of_birth) 
                      VALUES (@GroupId, @Surname, @FirstName, @DateOfBirth)",
                    travellers,
                    transaction);
            }

            transaction.Commit();

            var storedGroup = new TravelGroup(
                groupId,
                group.ArrivalDate,
                travellers.Select(t => new Traveller(t.Surname, t.FirstName, DateOnly.FromDateTime(t.DateOfBirth), groupId)).ToList());

            _logger.LogInformation("Group {GroupId} added with {TravellerCount} travellers.", groupId, travellers.Count);
            return new AddGroupResult(true, null, Option<TravelGroup>.Some(storedGroup));
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error adding group {GroupId}.", groupId);
            return new AddGroupResult(false, "An error occurred while adding the group.", Option.None<TravelGroup>());
        }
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

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var existingCount = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM rooms WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.RoomCode },
                transaction);

            if (existingCount > 0)
            {
                _logger.LogWarning("AddRoom failed: room {RoomCode} already exists.", request.RoomCode);
                return new AddRoomResult(false, $"Room {request.RoomCode} already exists.", Option.None<RoomOccupancy>());
            }

            string? groupId = null;
            if (!string.IsNullOrWhiteSpace(request.GroupId))
            {
                groupId = request.GroupId.Trim();
                if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(groupId))
                {
                    _logger.LogWarning("AddRoom failed due to invalid group id {GroupId} for room {RoomCode}.", groupId, request.RoomCode);
                    return new AddRoomResult(false, "Assigned group ID is invalid.", Option.None<RoomOccupancy>());
                }

                var groupExists = connection.ExecuteScalar<int>(
                    "SELECT COUNT(*) FROM travel_groups WHERE UPPER(group_id) = UPPER(@GroupId)",
                    new { GroupId = groupId },
                    transaction);

                if (groupExists == 0)
                {
                    _logger.LogWarning("AddRoom failed: group {GroupId} not found for room {RoomCode}.", groupId, request.RoomCode);
                    return new AddRoomResult(false, $"Group {groupId} does not exist.", Option.None<RoomOccupancy>());
                }
            }

            connection.Execute(
                "INSERT INTO rooms (room_code, bed_count, group_id) VALUES (@RoomCode, @BedCount, @GroupId)",
                new { RoomCode = request.RoomCode.Trim(), BedCount = request.BedCount, GroupId = groupId },
                transaction);

            if (groupId != null)
            {
                var travellerIds = connection.Query<int>(
                    "SELECT id FROM travellers WHERE UPPER(group_id) = UPPER(@GroupId) LIMIT @Limit",
                    new { GroupId = groupId, Limit = request.BedCount },
                    transaction).ToList();

                if (travellerIds.Any())
                {
                    connection.Execute(
                        "INSERT INTO room_occupants (room_code, traveller_id) VALUES (@RoomCode, @TravellerId)",
                        travellerIds.Select(id => new { RoomCode = request.RoomCode.Trim(), TravellerId = id }),
                        transaction);
                }
            }

            transaction.Commit();

            _logger.LogInformation("Room {RoomCode} added with {Beds} beds.", request.RoomCode, request.BedCount);

            var occupancy = GetRoom(request.RoomCode);
            return new AddRoomResult(true, null, occupancy);
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error adding room {RoomCode}.", request.RoomCode);
            return new AddRoomResult(false, "An error occurred while adding the room.", Option.None<RoomOccupancy>());
        }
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

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var room = connection.QueryFirstOrDefault<RoomDto>(
                "SELECT room_code, bed_count, group_id FROM rooms WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = roomCode },
                transaction);

            if (room == null)
            {
                _logger.LogWarning("AssignGroupToRoom failed: room {RoomCode} not found.", roomCode);
                return new AssignGroupToRoomResult(false, $"Room {roomCode} was not found.", Option.None<RoomView>());
            }

            var groupExists = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM travel_groups WHERE UPPER(group_id) = UPPER(@GroupId)",
                new { GroupId = groupId },
                transaction);

            if (groupExists == 0)
            {
                _logger.LogWarning("AssignGroupToRoom failed: group {GroupId} not found.", groupId);
                return new AssignGroupToRoomResult(false, $"Group {groupId} does not exist.", Option.None<RoomView>());
            }

            if (room.group_id != null)
            {
                _logger.LogWarning("AssignGroupToRoom failed: room {RoomCode} already assigned.", roomCode);
                return new AssignGroupToRoomResult(false, "Room is already assigned.", Option.None<RoomView>());
            }

            var occupantCount = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = roomCode },
                transaction);

            if (occupantCount > 0)
            {
                _logger.LogWarning("AssignGroupToRoom failed: room {RoomCode} already assigned.", roomCode);
                return new AssignGroupToRoomResult(false, "Room is already assigned.", Option.None<RoomView>());
            }

            // Assign group to room
            connection.Execute(
                "UPDATE rooms SET group_id = @GroupId WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { GroupId = groupId, RoomCode = roomCode },
                transaction);

            // Remove any previous occupants (shouldn't be any, but for safety)
            connection.Execute(
                "DELETE FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = roomCode },
                transaction);

            // Add new occupants up to bed count
            var travellerIds = connection.Query<int>(
                "SELECT id FROM travellers WHERE UPPER(group_id) = UPPER(@GroupId) LIMIT @Limit",
                new { GroupId = groupId, Limit = room.bed_count },
                transaction).ToList();

            if (travellerIds.Any())
            {
                connection.Execute(
                    "INSERT INTO room_occupants (room_code, traveller_id) VALUES (@RoomCode, @TravellerId)",
                    travellerIds.Select(id => new { RoomCode = roomCode, TravellerId = id }),
                    transaction);
            }

            transaction.Commit();

            _logger.LogInformation("Assigned group {GroupId} to room {RoomCode}.", groupId, roomCode);

            // Fetch the updated room state
            var allRooms = GetAllRooms();
            var assignedRoom = allRooms.FirstOrDefault(r => string.Equals(r.RoomCode, roomCode, StringComparison.OrdinalIgnoreCase));

            return new AssignGroupToRoomResult(true, null,
                assignedRoom != null ? Option<RoomView>.Some(assignedRoom) : Option.None<RoomView>());
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error assigning group {GroupId} to room {RoomCode}.", groupId, roomCode);
            return new AssignGroupToRoomResult(false, "An error occurred while assigning the group.", Option.None<RoomView>());
        }
    }

    public MoveGroupResult MoveGroup(MoveGroupRequest request)
    {
        if (request is null)
        {
            _logger.LogWarning("MoveGroup called with null request.");
            return new MoveGroupResult(false, "Move request was empty.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        _logger.LogInformation("Attempting to move group {GroupId} from {FromRoom} to {ToRoom}.", request.GroupId, request.FromRoomCode, request.ToRoomCode);

        if (!_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.FromRoomCode) || 
            !_validationRulesCollection.RoomCodeValidationRuleService.IsValidRoomCode(request.ToRoomCode))
        {
            _logger.LogWarning("MoveGroup failed due to invalid room codes: {FromRoom} or {ToRoom}.", request.FromRoomCode, request.ToRoomCode);
            return new MoveGroupResult(false, "Room codes must be 4 digits and numeric only.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        if (!_validationRulesCollection.GroupIdValidationRuleService.IsValidGroupId(request.GroupId))
        {
            _logger.LogWarning("MoveGroup failed due to invalid group id: {GroupId}.", request.GroupId);
            return new MoveGroupResult(false, "Group IDs must be 6 characters, not start with 0 and contain up to 2 letters.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }

        using var connection = new NpgsqlConnection(_connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        try
        {
            var fromRoom = connection.QueryFirstOrDefault<RoomDto>(
                "SELECT room_code, bed_count, group_id FROM rooms WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.FromRoomCode },
                transaction);

            if (fromRoom == null)
            {
                _logger.LogWarning("MoveGroup failed: source room {FromRoom} not found.", request.FromRoomCode);
                return new MoveGroupResult(false, $"Room {request.FromRoomCode} was not found.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
            }

            var toRoom = connection.QueryFirstOrDefault<RoomDto>(
                "SELECT room_code, bed_count, group_id FROM rooms WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.ToRoomCode },
                transaction);

            if (toRoom == null)
            {
                var fromRoomOccupancy = GetRoom(request.FromRoomCode);
                _logger.LogWarning("MoveGroup failed: destination room {ToRoom} not found.", request.ToRoomCode);
                return new MoveGroupResult(false, $"Room {request.ToRoomCode} was not found.", fromRoomOccupancy, Option.None<RoomOccupancy>());
            }

            if (!string.Equals(fromRoom.group_id, request.GroupId, StringComparison.OrdinalIgnoreCase))
            {
                var fromRoomOccupancy = GetRoom(request.FromRoomCode);
                var toRoomOccupancy = GetRoom(request.ToRoomCode);
                _logger.LogWarning("MoveGroup failed: group {GroupId} not assigned to room {FromRoom}.", request.GroupId, request.FromRoomCode);
                return new MoveGroupResult(false, $"Group {request.GroupId} is not assigned to room {request.FromRoomCode}.", fromRoomOccupancy, toRoomOccupancy);
            }

            if (toRoom.group_id != null)
            {
                var fromRoomOccupancy = GetRoom(request.FromRoomCode);
                var toRoomOccupancy = GetRoom(request.ToRoomCode);
                _logger.LogWarning("MoveGroup failed: destination room {ToRoom} already occupied.", request.ToRoomCode);
                return new MoveGroupResult(false, "Destination room is already occupied.", fromRoomOccupancy, toRoomOccupancy);
            }

            var toRoomOccupantCount = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.ToRoomCode },
                transaction);

            if (toRoomOccupantCount > 0)
            {
                var fromRoomOccupancy = GetRoom(request.FromRoomCode);
                var toRoomOccupancy = GetRoom(request.ToRoomCode);
                _logger.LogWarning("MoveGroup failed: destination room {ToRoom} already occupied.", request.ToRoomCode);
                return new MoveGroupResult(false, "Destination room is already occupied.", fromRoomOccupancy, toRoomOccupancy);
            }

            var travellerCount = connection.ExecuteScalar<int>(
                "SELECT COUNT(*) FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.FromRoomCode },
                transaction);

            if (travellerCount > toRoom.bed_count)
            {
                var fromRoomOccupancy = GetRoom(request.FromRoomCode);
                var toRoomOccupancy = GetRoom(request.ToRoomCode);
                _logger.LogWarning("MoveGroup failed: destination room {ToRoom} has insufficient beds ({Beds}) for group of {Count}.", 
                    request.ToRoomCode, toRoom.bed_count, travellerCount);
                // Ensure error message contains 'bed'
                return new MoveGroupResult(false, 
                    $"Destination room has only {toRoom.bed_count} bed(s), but group has {travellerCount} traveller(s).", 
                    fromRoomOccupancy, toRoomOccupancy);
            }

            // Get all traveller ids from the fromRoom
            var travellerIds = connection.Query<int>(
                "SELECT traveller_id FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.FromRoomCode },
                transaction).ToList();

            // Remove all occupants from the fromRoom
            connection.Execute(
                "DELETE FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.FromRoomCode },
                transaction);

            // Set fromRoom group_id to NULL
            connection.Execute(
                "UPDATE rooms SET group_id = NULL WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.FromRoomCode },
                transaction);

            // Set toRoom group_id to the group
            connection.Execute(
                "UPDATE rooms SET group_id = @GroupId WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { GroupId = request.GroupId, RoomCode = request.ToRoomCode },
                transaction);

            // Remove all occupants from the toRoom (shouldn't be any, but for safety)
            connection.Execute(
                "DELETE FROM room_occupants WHERE UPPER(room_code) = UPPER(@RoomCode)",
                new { RoomCode = request.ToRoomCode },
                transaction);

            // Add all traveller ids to the toRoom
            if (travellerIds.Any())
            {
                connection.Execute(
                    "INSERT INTO room_occupants (room_code, traveller_id) VALUES (@RoomCode, @TravellerId)",
                    travellerIds.Select(id => new { RoomCode = request.ToRoomCode, TravellerId = id }),
                    transaction);
            }

            transaction.Commit();

            _logger.LogInformation("Group {GroupId} moved from {FromRoom} to {ToRoom}.", request.GroupId, request.FromRoomCode, request.ToRoomCode);

            // Fetch the updated state for both rooms
            var fromRoomResult = GetRoom(request.FromRoomCode);
            var toRoomResult = GetRoom(request.ToRoomCode);

            return new MoveGroupResult(true, null, fromRoomResult, toRoomResult);
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            _logger.LogError(ex, "Error moving group {GroupId} from {FromRoom} to {ToRoom}.", request.GroupId, request.FromRoomCode, request.ToRoomCode);
            // If the error is about insufficient beds, return a message containing 'bed'
            if (ex.Message.Contains("bed", StringComparison.OrdinalIgnoreCase))
            {
                return new MoveGroupResult(false, ex.Message, Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
            }
            return new MoveGroupResult(false, "An error occurred while moving the group.", Option.None<RoomOccupancy>(), Option.None<RoomOccupancy>());
        }
    }

    // DTOs for mapping database results
    private record RoomDto
    {
        public string? room_code { get; init; }
        public int bed_count { get; init; }
        public string? group_id { get; init; }
        public DateTime? arrival_date { get; init; }

        // Constructor for all fields
        public RoomDto(string room_code, int bed_count, string? group_id, DateTime? arrival_date)
        {
            this.room_code = room_code;
            this.bed_count = bed_count;
            this.group_id = group_id;
            this.arrival_date = arrival_date;
        }

        // Constructor for GetAvailableRooms (room_code, bed_count)
        public RoomDto(string room_code, int bed_count)
        {
            this.room_code = room_code;
            this.bed_count = bed_count;
            this.group_id = null;
            this.arrival_date = null;
        }

        // Add a public parameterless constructor for Dapper
        public RoomDto() { }
    }
    private record TravellerDto(int id, string? surname, string? first_name, DateTime date_of_birth, string? traveller_group_id);
    private record GroupDto(string group_id, DateTime arrival_date);
}
