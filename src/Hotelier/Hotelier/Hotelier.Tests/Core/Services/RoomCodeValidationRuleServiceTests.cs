using Hotelier.Core.Services;

namespace Hotelier.Tests;

public abstract class RoomCodeValidationRuleServiceTests
{
    protected abstract IRoomCodeValidationRuleService CreateService();

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("101")] // too short
    [InlineData("10101")] // too long
    [InlineData("10A1")] // non-digit
    [InlineData("10 1")] // whitespace inside
    public void Invalid_RoomCodes_ReturnFalse(string? roomCode)
    {
        var sut = CreateService();

        var result = sut.IsValidRoomCode(roomCode ?? string.Empty);

        Assert.False(result);
    }

    [Theory]
    [InlineData("0101")]
    [InlineData("1234")]
    [InlineData("9999")]
    public void Valid_RoomCodes_ReturnTrue(string roomCode)
    {
        var sut = CreateService();

        var result = sut.IsValidRoomCode(roomCode);

        Assert.True(result);
    }
}

public sealed class FourDigitRoomCodeValidationRuleServiceTests : RoomCodeValidationRuleServiceTests
{
    protected override IRoomCodeValidationRuleService CreateService() => new FourDigitRoomCodeValidationRuleService();
}
