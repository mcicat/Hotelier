namespace Hotelier.Core.Services;

public static class ValidationRules
{
    public static bool IsValidRoomCode(string roomCode)
    {
        if (string.IsNullOrWhiteSpace(roomCode))
        {
            return false;
        }

        return roomCode.Length == 4 && roomCode.All(char.IsDigit);
    }

    public static bool IsValidGroupId(string groupId)
    {
        if (string.IsNullOrWhiteSpace(groupId) || groupId.Length != 6)
        {
            return false;
        }

        if (groupId[0] == '0')
        {
            return false;
        }

        var letterCount = groupId.Count(char.IsLetter);
        if (letterCount > 2)
        {
            return false;
        }

        return groupId.All(char.IsLetterOrDigit);
    }
}
