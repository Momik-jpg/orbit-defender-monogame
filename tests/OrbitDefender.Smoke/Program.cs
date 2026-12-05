using OrbitDefender;

if (args.Length > 1)
{
    throw new ArgumentException("Use one optional PNG output path.");
}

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

if (args.Length == 1)
{
    using var output = File.Create(args[0]);
    game.SaveScenePreview(output);
    Console.WriteLine($"Wrote rendered menu preview: {viewport.Width}x{viewport.Height}.");
}
