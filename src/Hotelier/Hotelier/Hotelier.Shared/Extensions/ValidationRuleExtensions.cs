using Hotelier.Core.Services;

using Microsoft.Extensions.DependencyInjection;

namespace Hotelier.Shared.Extensions;

public static class ValidationRuleExtensions 
{
    public static void AddDefaultValidationRules(this IServiceCollection services)
    {
        services.AddTransient<IGroupIdValidationRuleService, TwoLetterMaxGroupIdValidationRuleService>();
        services.AddTransient<IRoomCodeValidationRuleService, FourDigitRoomCodeValidationRuleService>();
        services.AddTransient<ValidationRulesCollection>();
    }
}
