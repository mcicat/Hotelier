using Hotelier.Core.Contracts;
using Hotelier.Core.Models;
using Hotelier.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace Hotelier.Tests.Core.Services;

public sealed class InMemoryRoomOccupancyServiceTests : IRoomOccupancyServiceTests
{
    protected override IRoomOccupancyService CreateService()
    {
        var service = new InMemoryRoomOccupancyService(NullLogger<InMemoryRoomOccupancyService>.Instance, new()
        {
            GroupIdValidationRuleService = new GroupIdDummyValidationService(),
            RoomCodeValidationRuleService = new RoomCodeDummyValidationService()
        });
        service.SeedWithDummyData();
        return service;
    }
}

public abstract class IRoomOccupancyServiceTests
{
    protected abstract IRoomOccupancyService CreateService();

    #region GetRoom Tests

    [Fact]
    public void GetRoom_InvalidCode_ReturnsNone()
    {
        var sut = CreateService();

        var result = sut.GetRoom("abc");

        Assert.False(result.HasValue);
    }

    [Fact]
    public void GetRoom_ExistingRoom_ReturnsOccupancy()
    {
        var sut = CreateService();

        var result = sut.GetRoom("0101");

        Assert.True(result.HasValue);
        Assert.Equal("0101", result.Value.RoomCode);
    }

    [Fact]
    public void GetRoom_NonExistingRoom_ReturnsNone()
    {
        var sut = CreateService();

        var result = sut.GetRoom("9999");

        Assert.False(result.HasValue);
    }

    #endregion

    #region GetRoomsByGroup Tests

    [Fact]
    public void GetRoomsByGroup_InvalidId_ReturnsEmpty()
    {
        var sut = CreateService();

        var rooms = sut.GetRoomsByGroup("bad");

        Assert.Empty(rooms);
    }

    [Fact]
    public void GetRoomsByGroup_ValidId_ReturnsRooms()
    {
        var sut = CreateService();

        var rooms = sut.GetRoomsByGroup("A12345");

        Assert.NotEmpty(rooms);
        Assert.All(rooms, r => Assert.Equal("A12345", r.GroupId));
    }

    #endregion

    #region GetOccupiedRooms Tests

    [Fact]
    public void GetOccupiedRooms_ValidDate_ReturnsRoomsForThatDate()
    {
        var sut = CreateService();
        var today = DateOnly.FromDateTime(DateTime.Today);

        var rooms = sut.GetOccupiedRooms(today);

        Assert.All(rooms, r => Assert.Equal(today, r.ArrivalDate));
    }

    #endregion

    #region GetAllRooms Tests

    [Fact]
    public void GetAllRooms_ReturnsAllRooms()
    {
        var sut = CreateService();

        var rooms = sut.GetAllRooms();

        Assert.NotEmpty(rooms);
    }

    #endregion

    #region GetAvailableRooms Tests

    [Fact]
    public void GetAvailableRooms_ReturnsOnlyUnoccupiedRooms()
    {
        var sut = CreateService();

        var rooms = sut.GetAvailableRooms();

        Assert.All(rooms, r =>
        {
            Assert.Null(r.GroupId);
            Assert.Empty(r.Travellers);
        });
    }

    #endregion

    #region GetAllGroups Tests

    [Fact]
    public void GetAllGroups_ReturnsAllGroups()
    {
        var sut = CreateService();

        var groups = sut.GetAllGroups();

        Assert.NotEmpty(groups);
    }

    #endregion

    #region AddGroup Tests

    [Fact]
    public void AddGroup_ValidGroup_ReturnsSuccess()
    {
        var sut = CreateService();
        var group = new TravelGroup("Z99999", DateOnly.FromDateTime(DateTime.Today), new List<Traveller>
        {
            new("Doe", "John", new DateOnly(1990, 1, 1), "Z99999")
        });

        var result = sut.AddGroup(group);

        Assert.True(result.Success);
        Assert.True(result.Group.HasValue);
    }

    [Fact]
    public void AddGroup_DuplicateGroupId_ReturnsFail()
    {
        var sut = CreateService();
        var group = new TravelGroup("A12345", DateOnly.FromDateTime(DateTime.Today), new List<Traveller>
        {
            new("Doe", "John", new DateOnly(1990, 1, 1), "A12345")
        });

        var result = sut.AddGroup(group);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void AddGroup_NullGroup_ReturnsFail()
    {
        var sut = CreateService();

        var result = sut.AddGroup(null!);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    #endregion

    #region AddRoom Tests

    [Fact]
    public void AddRoom_ValidRoom_ReturnsSuccess()
    {
        var sut = CreateService();
        var request = new AddRoomRequest("9999", 2, null);

        var result = sut.AddRoom(request);

        Assert.True(result.Success);
        // Empty rooms return Option.None for RoomOccupancy
    }

    [Fact]
    public void AddRoom_ValidRoomWithGroup_ReturnsSuccess()
    {
        var sut = CreateService();
        var request = new AddRoomRequest("9999", 3, "B98777");

        var result = sut.AddRoom(request);

        Assert.True(result.Success);
        Assert.True(result.Room.HasValue);
        Assert.Equal("9999", result.Room.Value.RoomCode);
        Assert.Equal("B98777", result.Room.Value.GroupId);
    }

    [Fact]
    public void AddRoom_DuplicateRoomCode_ReturnsFail()
    {
        var sut = CreateService();
        var request = new AddRoomRequest("0101", 2, null);

        var result = sut.AddRoom(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void AddRoom_InvalidBedCount_ReturnsFail()
    {
        var sut = CreateService();
        var request = new AddRoomRequest("9999", 0, null);

        var result = sut.AddRoom(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    #endregion

    #region AssignGroupToRoom Tests

    [Fact]
    public void AssignGroupToRoom_ValidAssignment_ReturnsSuccess()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 3, null));

        var result = sut.AssignGroupToRoom("9999", "B98777");

        Assert.True(result.Success);
        Assert.True(result.Room.HasValue);
    }

    [Fact]
    public void AssignGroupToRoom_NonExistentRoom_ReturnsFail()
    {
        var sut = CreateService();

        var result = sut.AssignGroupToRoom("8888", "A12345");

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void AssignGroupToRoom_NonExistentGroup_ReturnsFail()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 2, null));

        var result = sut.AssignGroupToRoom("9999", "X99999");

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void AssignGroupToRoom_AlreadyOccupiedRoom_ReturnsFail()
    {
        var sut = CreateService();

        var result = sut.AssignGroupToRoom("0101", "B98777");

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    #endregion

    #region MoveGroup Tests

    [Fact]
    public void MoveGroup_ValidMove_ReturnsSuccess()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 3, null));
        var request = new MoveGroupRequest("0101", "9999", "A12345");

        var result = sut.MoveGroup(request);

        Assert.True(result.Success);
        // FromRoom will be Option.None after move as it becomes empty
        Assert.True(result.ToRoom.HasValue);
        Assert.Equal("9999", result.ToRoom.Value.RoomCode);
        Assert.Equal("A12345", result.ToRoom.Value.GroupId);
    }

    [Fact]
    public void MoveGroup_NullRequest_ReturnsFail()
    {
        var sut = CreateService();

        var result = sut.MoveGroup(null!);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void MoveGroup_InvalidFromRoom_ReturnsFail()
    {
        var sut = CreateService();
        var request = new MoveGroupRequest("8888", "0202", "A12345");

        var result = sut.MoveGroup(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void MoveGroup_InvalidToRoom_ReturnsFail()
    {
        var sut = CreateService();
        var request = new MoveGroupRequest("0101", "8888", "A12345");

        var result = sut.MoveGroup(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void MoveGroup_GroupNotInFromRoom_ReturnsFail()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 3, null));
        var request = new MoveGroupRequest("0101", "9999", "B98777");

        var result = sut.MoveGroup(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void MoveGroup_ToRoomAlreadyOccupied_ReturnsFail()
    {
        var sut = CreateService();
        var request = new MoveGroupRequest("0101", "0102", "A12345");

        var result = sut.MoveGroup(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
    }

    [Fact]
    public void MoveGroup_InsufficientBedsInToRoom_ReturnsFail()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 1, null));
        var request = new MoveGroupRequest("0101", "9999", "A12345");

        var result = sut.MoveGroup(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.Contains("bed", result.Error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void MoveGroup_ClearsFromRoomAfterMove()
    {
        var sut = CreateService();
        sut.AddRoom(new AddRoomRequest("9999", 3, null));
        var request = new MoveGroupRequest("0101", "9999", "A12345");

        var result = sut.MoveGroup(request);

        Assert.True(result.Success);
        // After move, the from room should be available
        var availableRooms = sut.GetAvailableRooms();
        Assert.Contains(availableRooms, r => r.RoomCode == "0101");
    }

    #endregion
}