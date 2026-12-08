using Microsoft.Xna.Framework;
using OrbitDefender.Core;
using OrbitDefender.Models;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class OverlayLayoutTests
{
    [Theory]
    [InlineData(1280, 720)]
    [InlineData(640, 360)]
    [InlineData(800, 400)]
    [InlineData(640, 720)]
    [InlineData(1920, 1080)]
    public void FitsAndCentersTheWholeOverlay(int width, int height)
    {
        var matrix = OverlayLayout.FitToViewport(width, height);
        var topLeft = Vector2.Transform(Vector2.Zero, matrix);
        var bottomRight = Vector2.Transform(new Vector2(GameSettings.WindowWidth, GameSettings.WindowHeight), matrix);
        var center = (topLeft + bottomRight) * 0.5f;

        Assert.InRange(topLeft.X, 0, width);
        Assert.InRange(topLeft.Y, 0, height);
        Assert.InRange(bottomRight.X, 0, width + 0.01f);
        Assert.InRange(bottomRight.Y, 0, height + 0.01f);
        Assert.InRange(center.X, width * 0.5f - 1f, width * 0.5f + 0.01f);
        Assert.InRange(center.Y, height * 0.5f - 1f, height * 0.5f + 0.01f);
        Assert.Equal(matrix.M11, matrix.M22);
    }

    [Fact]
    public void LongLegacyPilotNamesDoNotPushTheScoreOrLevelOffTheRow()
    {
        var entry = new HighScoreEntry
        {
            PlayerName = new string('A', 20) + "🧪" + new string('B', 600),
            Score = 321,
            Level = 8
        };

        Assert.Equal($"2. {new string('A', 20)}...  321 P  L8", OverlayLayout.HighScoreLine(2, entry));
        Assert.Contains("🧪", entry.PlayerName);
    }

    [Theory]
    [InlineData('ä', 'Ä')]
    [InlineData('ö', 'Ö')]
    [InlineData('ü', 'Ü')]
    [InlineData('ß', 'ẞ')]
    public void GermanLettersHaveTheirOwnReadablePixelGlyph(char lower, char upper)
    {
        var glyph = OrbitDefenderGame.ResolvePixelGlyph(lower);
        Assert.Equal(OrbitDefenderGame.ResolvePixelGlyph(upper), glyph);
        Assert.NotEqual(OrbitDefenderGame.ResolvePixelGlyph('?'), glyph);
        Assert.Equal(7, glyph.Length);
        Assert.All(glyph, row => Assert.Equal(5, row.Length));
    }

    [Theory]
    [InlineData('à', 'À', 'A')]
    [InlineData('é', 'É', 'E')]
    [InlineData('è', 'È', 'E')]
    [InlineData('ë', 'Ë', 'E')]
    [InlineData('ç', 'Ç', 'C')]
    public void FrenchNameLettersAreNotReplacedByQuestionMarksOrUnaccentedLetters(
        char lower, char upper, char plain)
    {
        var glyph = OrbitDefenderGame.ResolvePixelGlyph(lower);
        Assert.Equal(OrbitDefenderGame.ResolvePixelGlyph(upper), glyph);
        Assert.NotEqual(OrbitDefenderGame.ResolvePixelGlyph('?'), glyph);
        Assert.NotEqual(OrbitDefenderGame.ResolvePixelGlyph(plain), glyph);
        Assert.Equal(7, glyph.Length);
        Assert.All(glyph, row => Assert.Equal(5, row.Length));
    }

    [Fact]
    public void ComposedFrenchNameKeepsItsWidthAndOriginalStoredText()
    {
        const string text = "LE\u0301A FRANC\u0327OIS";
        var entry = new HighScoreEntry { PlayerName = text, Score = 200, Level = 4 };
        Assert.Equal("1. LÉA FRANÇOIS  200 P  L4", OverlayLayout.HighScoreLine(1, entry));
        Assert.Equal(text, entry.PlayerName);
    }

    [Fact]
    public void DecomposedPilotNameUsesTheSameGlyphsWithoutChangingStoredText()
    {
        const string decomposed = "JO\u0308RG MU\u0308LLER";
        var entry = new HighScoreEntry { PlayerName = decomposed, Score = 180, Level = 3 };

        Assert.Equal("1. JÖRG MÜLLER  180 P  L3", OverlayLayout.HighScoreLine(1, entry));
        Assert.Equal(decomposed, entry.PlayerName);
    }

    [Fact]
    public void TheColumnLimitUsesComposedDisplayCharactersBeforeTruncating()
    {
        string leading = new string('A', 23);
        var entry = new HighScoreEntry { PlayerName = leading + "a\u0308", Score = 97, Level = 5 };

        Assert.Equal($"1. {leading}Ä  97 P  L5", OverlayLayout.HighScoreLine(1, entry));
        Assert.Equal(25, entry.PlayerName.Length);
    }

    [Fact]
    public void CompactPilotNamesKeepTheSameScoreRow()
    {
        var entry = new HighScoreEntry { PlayerName = "Pilot 1", Score = 180, Level = 3 };
        Assert.Equal("1. PILOT 1  180 P  L3", OverlayLayout.HighScoreLine(1, entry));
    }
}
