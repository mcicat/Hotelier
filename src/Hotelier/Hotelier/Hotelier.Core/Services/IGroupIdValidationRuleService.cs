namespace Hotelier.Core.Services;

public interface IGroupIdValidationRuleService
{
    public bool IsValidGroupId(string groupId);
}

public class TwoLetterMaxGroupIdValidationRuleService : IGroupIdValidationRuleService
{
    public bool IsValidGroupId(string groupId)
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