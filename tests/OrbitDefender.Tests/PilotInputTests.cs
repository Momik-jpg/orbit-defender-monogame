using OrbitDefender.Core;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class PilotInputTests
{
    [Theory]
    [InlineData(GameMode.GameOver, 'r')]
    [InlineData(GameMode.GameOver, '\b')]
    [InlineData(GameMode.Playing, 'ä')]
    [InlineData(GameMode.Paused, '\b')]
    public void KeyboardCommandsOutsideMenuDoNotEditPilotName(GameMode mode, char character)
    {
        Assert.Equal("PILOT", OrbitDefenderGame.EditPilotName("PILOT", mode, character));
    }

    [Fact]
    public void MenuUsesPrintableTextFromTheKeyboardLayoutOnce()
    {
        var pilot = "";
        foreach (char character in "jÖrg é-1\b2")
        {
            pilot = OrbitDefenderGame.EditPilotName(pilot, GameMode.Menu, character);
        }

        Assert.Equal("JÖRG É-2", pilot);
    }

    [Theory]
    [InlineData("", ' ', "")]
    [InlineData("AL ", ' ', "AL ")]
    [InlineData("AL", '\r', "AL")]
    [InlineData("AL", '?', "AL")]
    [InlineData("AL", 'Ж', "AL")]
    [InlineData("AL", '\uD800', "AL")]
    [InlineData("AL", '\t', "AL")]
    [InlineData("AL", '\u0308', "AL")]
    [InlineData("JORG", '\b', "JOR")]
    [InlineData("", '\b', "")]
    [InlineData("ABCD1234567O", 'X', "ABCD1234567O")]
    [InlineData("ABCD1234567O", '\u0308', "ABCD1234567Ö")]
    [InlineData("E", '\u0301', "É")]
    public void MenuPreservesLengthAndOnlyDrawsSupportedNameCharacters(
        string name, char character, string expected)
    {
        Assert.Equal(expected, OrbitDefenderGame.EditPilotName(name, GameMode.Menu, character));
    }
}
