namespace Hotelier.Core.Services;

public interface IRoomCodeValidationRuleService
{
    public bool IsValidRoomCode(string roomCode);
}

public class FourDigitRoomCodeValidationRuleService : IRoomCodeValidationRuleService
{
    public bool IsValidRoomCode(string roomCode)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
        {
            return false;
        }

        return roomCode.Length == 4 && roomCode.All(char.IsDigit);
    }
}
