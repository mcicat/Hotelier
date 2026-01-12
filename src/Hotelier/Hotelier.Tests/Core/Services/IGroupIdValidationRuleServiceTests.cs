using System.Reflection.Metadata;

using Hotelier.Core.Services;

namespace Hotelier.Tests.Core.Services;

public abstract class IGroupIdValidationRuleServiceTests
{
    protected abstract IGroupIdValidationRuleService CreateService();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_GroupIds_ReturnFalse(string? groupId)
    {
        var sut = CreateService();

        var result = sut.IsValidGroupId(groupId ?? string.Empty);

        Assert.False(result);
    }
}

public class GroupIdDummyValidationService : IGroupIdValidationRuleService
{
    public bool IsValidGroupId(string groupId) => !string.IsNullOrWhiteSpace(groupId);
}

public sealed class GroupIdDummyValidationRuleServiceTests : IGroupIdValidationRuleServiceTests
{
    protected override IGroupIdValidationRuleService CreateService() => new GroupIdDummyValidationService();
}


public sealed class TwoLetterMaxGroupIdValidationRuleServiceTests : IGroupIdValidationRuleServiceTests
{
    protected override IGroupIdValidationRuleService CreateService() => new TwoLetterMaxGroupIdValidationRuleService();

    [Theory]
    [InlineData("12345")] // too short
    [InlineData("1234567")] // too long
    [InlineData("012345")] // starts with 0
    [InlineData("ABCDEF")] // too many letters (6)
    [InlineData("A1234$")] // non-alphanumeric
    public void Invalid_GroupIds_ReturnFalse(string? groupId)
    {
        var sut = CreateService();

        var result = sut.IsValidGroupId(groupId ?? string.Empty);

        Assert.False(result);
    }


    [Theory]
    [InlineData("A12345")]
    [InlineData("C1D234")]
    [InlineData("B98765")]
    [InlineData("11AB22")]
    public void Valid_GroupIds_ReturnTrue(string groupId)
    {
        var sut = CreateService();

        var result = sut.IsValidGroupId(groupId);

        Assert.True(result);
    }
}

