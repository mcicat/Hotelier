using Hotelier.Core.Contracts;
using Hotelier.Core.Services;

using Microsoft.Extensions.Logging.Abstractions;

namespace Hotelier.Tests.Core.Services;

public sealed class InMemoryRoomOccupancyServiceTests : IRoomOccupancyServiceTests
{
    protected override IRoomOccupancyService CreateService() => new InMemoryRoomOccupancyService(NullLogger<InMemoryRoomOccupancyService>.Instance, new()
    {
        GroupIdValidationRuleService = new GroupIdDummyValidationService(),
        RoomCodeValidationRuleService = new RoomCodeDummyValidationService()
    });
}

public abstract class IRoomOccupancyServiceTests
{
    protected abstract IRoomOccupancyService CreateService();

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
    public void GetRoomsByGroup_InvalidId_ReturnsEmpty()
    {
        var sut = CreateService();

        var rooms = sut.GetRoomsByGroup("bad");

        Assert.Empty(rooms);
    }

    [Fact]
    public void MoveTraveller_InvalidCodes_Fails()
    {
        var sut = CreateService();
        var request = new MoveTravellerRequest("abcd", "efgh", "Smith", "John", new DateOnly(2000, 1, 1));

        var result = sut.MoveTraveller(request);

        Assert.False(result.Success);
        Assert.NotNull(result.Error);
        Assert.False(result.FromRoom.HasValue);
        Assert.False(result.ToRoom.HasValue);
    }

    [Fact]
    public void MoveTraveller_Succeeds_UpdatesOccupancies()
    {
        var sut = CreateService();
        var request = new MoveTravellerRequest("0102", "0202", "Turner", "Maya", new DateOnly(1986, 11, 23));

        var result = sut.MoveTraveller(request);

        Assert.True(result.Success);
        Assert.True(result.FromRoom.HasValue);
        Assert.True(result.ToRoom.HasValue);

        var updatedFrom = sut.GetRoom("0102");
        var updatedTo = sut.GetRoom("0202");

        Assert.True(updatedFrom.HasValue);
        Assert.True(updatedTo.HasValue);

        Assert.DoesNotContain(updatedFrom.Value.Travellers, t => t.Surname == "Turner" && t.FirstName == "Maya");
        Assert.Contains(updatedTo.Value.Travellers, t => t.Surname == "Turner" && t.FirstName == "Maya");
        Assert.Equal("C1D234", updatedTo.Value.GroupId);
    }
}