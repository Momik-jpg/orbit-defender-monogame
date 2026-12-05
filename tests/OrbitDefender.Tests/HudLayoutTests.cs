using System.Globalization;
using OrbitDefender.Core;
using Xunit;

namespace OrbitDefender.Tests;

public sealed class HudLayoutTests
{
    [Theory]
    [InlineData(1280, 1, 2)]
    [InlineData(320, 2, 2)]
    [InlineData(160, 2, 1)]
    public void OneOrMoreRowsKeepEveryMetricAndTheCooldownInsideTheWindow(int width, int rowCount, int expectedScale)
    {
        var session = new GameSession();
        session.Reset();
        session.AddScore(34210);
        session.AddSurvivalTime(62.3);

        var (rows, scale, margin, barWidth) = OrbitDefenderGame.BuildHudLayout(session, width);

        Assert.Equal(rowCount, rows.Count);
        Assert.Equal(expectedScale, scale);
        Assert.Equal($"SCORE 34210  LIVES {session.Lives}  LEVEL {session.Level}  TIME 62.3", string.Join("  ", rows));
        Assert.All(rows, row =>
            Assert.InRange((row.Length * 6 - 1) * scale, 1, width - 2 * margin));
        Assert.InRange(barWidth, 1, width - 2 * margin);
    }

    [Fact]
    public void TimeUsesThePixelFontsDecimalPointUnderGermanCulture()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("de-DE");
            var session = new GameSession();
            session.Reset();
            session.AddSurvivalTime(1.5);

            var layout = OrbitDefenderGame.BuildHudLayout(session, 320);

            Assert.Contains("TIME 1.5", string.Join(" ", layout.Rows));
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }
}
