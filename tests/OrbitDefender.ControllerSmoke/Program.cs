using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using OrbitDefender;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

var sdlPath = Path.Combine(AppContext.BaseDirectory, "runtimes/linux-x64/native/libSDL2-2.0.so.0");
NativeLibrary.SetDllImportResolver(typeof(Sdl).Assembly, (name, _, _) =>
    name == "probe-sdl" ? NativeLibrary.Load(sdlPath) : IntPtr.Zero);
var keyboard = new KeyboardFixture();
var input = new InputService(() => keyboard.State, () => GamePad.GetState(PlayerIndex.One, GamePadDeadZone.None));
using var game = new OrbitDefenderGame(new NoScores(), input);
var scenario = new ControllerScenario(game, input, keyboard);
game.Components.Add(scenario);
game.Run();
if (!scenario.Completed) throw new InvalidOperationException("The game exited before the controller check completed.");

sealed class KeyboardFixture
{
    public KeyboardState State { get; set; }
}

sealed class ControllerScenario(OrbitDefenderGame game, InputService input, KeyboardFixture keyboard) : GameComponent(game)
{
    private const int GameControllerType = 1;
    private const int ButtonA = 0;
    private const int AxisLeftX = 0;
    private IntPtr _handle;
    private int _device = -1;
    private int _phase;
    private int _frames;
    private int _stableFrames;
    public bool Completed => _phase == 7;

    public override void Initialize()
    {
        Attach();
        base.Initialize();
    }

    private void Attach()
    {
        _device = Sdl.Attach(GameControllerType, 6, 21, 0);
        if (_device < 0) Fail("Could not attach the virtual gamepad");
        _handle = Sdl.Open(_device);
        if (_handle == IntPtr.Zero) Fail("Could not open the virtual gamepad");
        Console.WriteLine($"Virtual SDL controller index {_device}; SDL recognizes controller: {Sdl.IsGameController(_device)}");
    }

    private void Detach()
    {
        Sdl.Close(_handle);
        _handle = IntPtr.Zero;
        if (Sdl.Detach(_device) < 0) Fail("Could not disconnect the virtual gamepad");
        _device = -1;
    }

    private void VerifySmallText(string name, int firstRow, Color ink, bool requireGamepadWidth = false)
    {
        var outputDirectory = Environment.GetEnvironmentVariable("ORBIT_CONTROLLER_PREVIEW_DIR")
            ?? throw new InvalidOperationException("Set ORBIT_CONTROLLER_PREVIEW_DIR to a temporary preview directory.");
        Directory.CreateDirectory(outputDirectory);
        using var preview = new MemoryStream();
        game.SaveScenePreview(preview, width: 640, height: 360);
        preview.Position = 0;
        using var texture = Texture2D.FromStream(game.GraphicsDevice, preview);
        var pixels = new Color[texture.Width * texture.Height];
        texture.GetData(pixels);
        var controllerHintIsWider = false;
        for (var y = firstRow; y < firstRow + 7; y++)
        {
            var row = pixels.AsSpan(y * texture.Width, texture.Width);
            if (!row.Contains(ink))
                throw new InvalidOperationException($"{name} lost a text line at 640×360.");
            controllerHintIsWider |= row.Slice(100, 80).Contains(ink);
        }
        if (requireGamepadWidth && !controllerHintIsWider)
            throw new InvalidOperationException("The connected controller did not show its longer menu hint.");
        preview.Position = 0;
        using var output = File.Create(Path.Combine(outputDirectory, name + ".png"));
        preview.CopyTo(output);
        Console.WriteLine($"{name}: seven visible text rows at 640×360.");
    }

    private static void Fail(string message) => throw new InvalidOperationException(
        message + ": " + (Marshal.PtrToStringUTF8(Sdl.GetError()) ?? ""));

    public override void Update(GameTime time)
    {
        if (++_frames > 240) Fail($"Timed out in phase {_phase}, game active {game.IsActive}, pad connected {input.HasGamepad}, mode {game.CurrentMode}");
        switch (_phase)
        {
            case 0 when input.HasGamepad:
                VerifySmallText("controller-menu", 132, new Color(200, 211, 224), requireGamepadWidth: true);
                if (Sdl.SetButton(_handle, ButtonA, 1) < 0) Fail("Could not press A");
                Sdl.JoystickUpdate();
                _phase++;
                break;
            case 1 when game.CurrentMode == GameMode.Playing:
                if (Sdl.SetButton(_handle, ButtonA, 0) < 0 || Sdl.SetAxis(_handle, AxisLeftX, 16384) < 0)
                    Fail("Could not set half-stick");
                Sdl.JoystickUpdate();
                _phase++;
                break;
            case 2 when input.MovementDirection.X is >= 0.45f and <= 0.55f:
                Console.WriteLine("A starts the real game and half-stick reaches its production InputService.");
                keyboard.State = new KeyboardState(Keys.R); // Restart has no action during an active run.
                Detach();
                _phase++;
                break;
            case 3 when !input.HasGamepad && game.CurrentMode == GameMode.Paused:
                VerifySmallText("controller-disconnected", 184, Color.White);
                Console.WriteLine("Disconnecting the active virtual SDL pad pauses the real game even with R held.");
                keyboard.State = default;
                Attach();
                if (Sdl.SetButton(_handle, ButtonA, 1) < 0) Fail("Could not hold A on reconnect");
                Sdl.JoystickUpdate();
                _phase++;
                break;
            case 4 when input.HasGamepad:
                if (game.CurrentMode != GameMode.Paused) Fail("Held A resumed unexpectedly after reconnect");
                if (++_stableFrames >= 4)
                {
                    if (Sdl.SetButton(_handle, ButtonA, 0) < 0) Fail("Could not release A");
                    Sdl.JoystickUpdate();
                    _phase++;
                }
                break;
            case 5:
                if (Sdl.SetButton(_handle, ButtonA, 1) < 0) Fail("Could not press fresh A");
                Sdl.JoystickUpdate();
                _phase++;
                break;
            case 6 when game.CurrentMode == GameMode.Playing:
                Console.WriteLine("Reconnecting while holding A leaves the game paused; a fresh A resumes it.");
                Detach();
                game.Exit();
                _phase++;
                break;
        }
        base.Update(time);
    }
}

sealed class NoScores : IHighScoreService
{
    public bool TryLoad(out IReadOnlyList<HighScoreEntry> entries) { entries = []; return true; }
    public IReadOnlyList<HighScoreEntry> Load() => [];
    public HighScoreRecordOutcome RecordWithOutcome(string name, int score, int level) =>
        throw new InvalidOperationException("Controller tests never write scores");
}

static class Sdl
{
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickAttachVirtual", CallingConvention = CallingConvention.Cdecl)] public static extern int Attach(int type, int axes, int buttons, int hats);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickOpen", CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr Open(int index);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickClose", CallingConvention = CallingConvention.Cdecl)] public static extern void Close(IntPtr joystick);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickDetachVirtual", CallingConvention = CallingConvention.Cdecl)] public static extern int Detach(int index);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickSetVirtualAxis", CallingConvention = CallingConvention.Cdecl)] public static extern int SetAxis(IntPtr joystick, int axis, short value);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickSetVirtualButton", CallingConvention = CallingConvention.Cdecl)] public static extern int SetButton(IntPtr joystick, int button, byte value);
    [DllImport("probe-sdl", EntryPoint = "SDL_JoystickUpdate", CallingConvention = CallingConvention.Cdecl)] public static extern void JoystickUpdate();
    [DllImport("probe-sdl", EntryPoint = "SDL_IsGameController", CallingConvention = CallingConvention.Cdecl)] public static extern int IsGameController(int index);
    [DllImport("probe-sdl", EntryPoint = "SDL_GetError", CallingConvention = CallingConvention.Cdecl)] public static extern IntPtr GetError();
}
