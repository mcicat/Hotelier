using Hotelier.Core.Services;

namespace Hotelier.Tests.Core.Services;

internal sealed class RoomCodeDummyValidationService : IRoomCodeValidationRuleService
{
    public bool IsValidRoomCode(string roomCode) => true;
}
