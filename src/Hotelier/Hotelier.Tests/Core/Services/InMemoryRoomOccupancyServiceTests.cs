using Hotelier.Core.Services;

namespace Hotelier.Tests;

public sealed class InMemoryRoomOccupancyServiceTests : IRoomOccupancyServiceTests
{
    protected override IRoomOccupancyService CreateService() => new InMemoryRoomOccupancyService();
}
