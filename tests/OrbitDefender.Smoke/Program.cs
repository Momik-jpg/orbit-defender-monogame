using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using OrbitDefender;

using var game = new OrbitDefenderGame();
var capture = args.Length == 1 ? new PreviewCapture(game, args[0]) : null;
if (capture is not null)
{
    game.Components.Add(capture);
}
for (var frame = 0; frame < 3; frame++)
{
    game.RunOneFrame();
}

var viewport = game.GraphicsDevice.Viewport;
if (viewport.Width <= 0 || viewport.Height <= 0)
{
    throw new InvalidOperationException("Orbit Defender did not initialise a valid OpenGL viewport.");
}
if (capture is not null && !capture.Saved)
{
    throw new InvalidOperationException("Orbit Defender did not create the requested preview.");
}

Console.WriteLine($"Orbit Defender OpenGL startup OK: {viewport.Width}x{viewport.Height}.");

sealed class PreviewCapture(Game game, string outputPath) : DrawableGameComponent(game)
{
    public bool Saved { get; private set; }

    public override void Draw(GameTime gameTime)
    {
        if (Saved)
        {
            return;
        }

        // The game draws the menu before calling base.Draw, which invokes this component.
        var width = GraphicsDevice.PresentationParameters.BackBufferWidth;
        var height = GraphicsDevice.PresentationParameters.BackBufferHeight;
        var pixels = new Color[checked(width * height)];
        GraphicsDevice.GetBackBufferData(pixels);
        var first = pixels[0];
        if (pixels.All(pixel => pixel.R == first.R && pixel.G == first.G && pixel.B == first.B))
        {
            throw new InvalidOperationException("The rendered preview is a single colour.");
        }

        using var texture = new Texture2D(GraphicsDevice, width, height);
        texture.SetData(pixels);
        using var stream = File.Create(outputPath);
        texture.SaveAsPng(stream, width, height);
        Saved = true;

        Console.WriteLine($"Wrote rendered menu preview: {width}x{height}.");
    }
}
