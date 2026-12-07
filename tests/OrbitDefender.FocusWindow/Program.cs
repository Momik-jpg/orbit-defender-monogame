using System.Reflection;
using Microsoft.Xna.Framework;
using OrbitDefender;

using var game = new OrbitDefenderGame();
game.Components.Add(new NativeFocusObservation(game));
game.Run();

sealed class NativeFocusObservation(OrbitDefenderGame game) : GameComponent(game)
{
    private static readonly FieldInfo Mode = typeof(OrbitDefenderGame).GetField("_mode",
        BindingFlags.Instance | BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Cannot observe the game mode.");
    private string? _previous;

    public override void Update(GameTime gameTime)
    {
        // Observation only: native SDL focus and input drive the production game.
        var line = $"FOCUS {game.IsActive} {Mode.GetValue(game)}";
        if (line != _previous)
        {
            Console.WriteLine(line);
            Console.Out.Flush();
            _previous = line;
        }
    }
}
