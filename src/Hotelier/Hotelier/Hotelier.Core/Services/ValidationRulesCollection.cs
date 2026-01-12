namespace Hotelier.Core.Services;

public class ValidationRulesCollection
{
    public required IGroupIdValidationRuleService GroupIdValidationRuleService { get; init; }
    public required IRoomCodeValidationRuleService RoomCodeValidationRuleService { get; init; }
}
