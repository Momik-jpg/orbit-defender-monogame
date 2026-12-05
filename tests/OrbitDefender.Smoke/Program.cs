using OrbitDefender;

using var game = new OrbitDefenderGame();
for (var frame = 0; frame < 3; frame++)
{
    game.RunOneFrame();
}

var viewport = game.GraphicsDevice.Viewport;
if (viewport.Width <= 0 || viewport.Height <= 0)
{
    throw new InvalidOperationException("Orbit Defender did not initialise a valid OpenGL viewport.");
}

Console.WriteLine($"Orbit Defender OpenGL startup OK: {viewport.Width}x{viewport.Height}.");
