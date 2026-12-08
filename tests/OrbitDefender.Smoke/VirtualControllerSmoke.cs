using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using OrbitDefender;
using OrbitDefender.Core;
using OrbitDefender.Models;
using OrbitDefender.Services;

internal static class VirtualControllerSmoke
{
    public static void Run()
    {
        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("Run this SDL virtual-controller check on Linux.");
        }

        using var game = new OrbitDefenderGame(new NoDiskScores());
        using var probe = new ControllerProbe(game);
        game.Components.Add(probe);

        // Run the real SDL event pump. RunOneFrame does not process hot-plug events.
        game.Run();
        Require(probe.Completed, "The game exited before the controller scenario finished.");
        Console.WriteLine("Native SDL virtual controller: start, stick, detach, held reconnect, pause notice, deliberate resume OK.");
    }

    private sealed class ControllerProbe : GameComponent
    {
        private readonly OrbitDefenderGame _game;
        private readonly (string Name, GameMode Mode, Action Drive, Action Verify)[] _steps;
        private VirtualPad? _pad;
        private int _step;
        private int _frames;
        private int _activationFrames;
        public bool Completed { get; private set; }

        public ControllerProbe(OrbitDefenderGame game) : base(game)
        {
            _game = game;
            _steps =
            [
                ("neutral controller connected", GameMode.Menu,
                    () => _pad = new VirtualPad(), () => Require(ReadPad().IsConnected, "SDL controller was not visible to MonoGame.")),
                ("A starts the run", GameMode.Playing,
                    () => _pad!.SetButton(ButtonA, true), () => Require(ReadPad().IsButtonDown(Buttons.A), "A did not reach MonoGame.")),
                ("releasing A leaves the run playing", GameMode.Playing,
                    () => _pad!.SetButton(ButtonA, false), () => Require(ReadPad().IsButtonUp(Buttons.A), "A remained pressed.")),
                ("left stick during play", GameMode.Playing,
                    () => _pad!.SetHorizontal(20_000),
                    () => Require(ReadPad().ThumbSticks.Left.X > 0.5f, "Left stick did not reach MonoGame.")),
                ("disconnecting the active controller pauses", GameMode.Paused,
                    () => _pad!.Disconnect(),
                    () =>
                    {
                        Require(!ReadPad().IsConnected, "Removed controller is still visible to MonoGame.");
                        Require(_game.ControllerPauseNotice == "CONTROLLER GETRENNT", "The pause screen did not identify the disconnect.");
                    }),
                ("reconnecting with Start held does not resume", GameMode.Paused,
                    () => { _pad = new VirtualPad(); _pad.SetButton(ButtonStart, true); },
                    () =>
                    {
                        Require(ReadPad().IsButtonDown(Buttons.Start), "The reconnected Start button was not held.");
                        Require(_game.ControllerPauseNotice == "CONTROLLER WIEDER VERBUNDEN",
                            $"Recovered controller still shown incorrectly: {_game.ControllerPauseNotice}.");
                    }),
                ("releasing Start does not resume", GameMode.Paused,
                    () => _pad!.SetButton(ButtonStart, false), () => Require(ReadPad().IsButtonUp(Buttons.Start), "Start remained pressed.")),
                ("pressing Start again resumes", GameMode.Playing,
                    () => _pad!.SetButton(ButtonStart, true), () =>
                    {
                        Require(ReadPad().IsButtonDown(Buttons.Start), "Start press did not reach MonoGame.");
                        Require(_game.ControllerPauseNotice is null, "Controller notice leaked past deliberate resume.");
                    }),
                ("releasing after resume leaves the run playing", GameMode.Playing,
                    () => _pad!.SetButton(ButtonStart, false),
                    () => Require(ReadPad().IsButtonUp(Buttons.Start), "Start did not release after resuming.")),
                ("manual pause does not show a controller recovery notice", GameMode.Paused,
                    () => _pad!.SetButton(ButtonStart, true),
                    () => Require(_game.ControllerPauseNotice is null, "An ordinary pause showed a controller notice."))
            ];
        }

        public override void Update(GameTime gameTime)
        {
            if (Completed) return;
            if (!_game.IsActive)
            {
                Require(++_activationFrames < 150, "The SDL game window never became active.");
                return;
            }

            var step = _steps[_step];
            if (_frames++ == 0)
            {
                step.Drive();
                return;
            }

            // Let SDL process the previous tick's action, then verify stability.
            if (_frames < 3) return;
            Require(_game.CurrentMode == step.Mode, $"{step.Name}: expected {step.Mode}, got {_game.CurrentMode}.");
            step.Verify();
            if (_frames < 5) return;
            Console.WriteLine($"Passed: {step.Name}.");
            _frames = 0;
            if (++_step == _steps.Length)
            {
                Completed = true;
                _game.Exit();
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _pad?.Dispose();
            base.Dispose(disposing);
        }
    }

    private const int ButtonA = 0; // SDL_CONTROLLER_BUTTON_A
    private const int ButtonStart = 6; // SDL_CONTROLLER_BUTTON_START

    private static GamePadState ReadPad() => GamePad.GetState(PlayerIndex.One, GamePadDeadZone.None);

    private static void Require(bool condition, string error)
    {
        if (!condition) throw new InvalidOperationException(error);
    }

    private sealed class NoDiskScores : IHighScoreService
    {
        public IReadOnlyList<HighScoreEntry> Load() => Array.Empty<HighScoreEntry>();
        public HighScoreRecordOutcome RecordWithOutcome(string playerName, int score, int level) =>
            throw new InvalidOperationException("Controller smoke test must not write scores.");
    }

    private sealed class VirtualPad : IDisposable
    {
        private readonly int _index;
        private nint _handle;
        private bool _attached;

        public VirtualPad()
        {
            const int gameControllerType = 1; // SDL_JOYSTICK_TYPE_GAMECONTROLLER
            _index = SDL_JoystickAttachVirtual(gameControllerType, 6, 21, 1);
            Require(_index >= 0, Error("attach virtual controller"));
            _attached = true;
            _handle = SDL_JoystickOpen(_index);
            if (_handle != 0) return;

            var error = Error("open virtual controller");
            SDL_JoystickDetachVirtual(_index);
            _attached = false;
            throw new InvalidOperationException(error);
        }

        public void SetButton(int button, bool down)
        {
            Require(SDL_JoystickSetVirtualButton(_handle, button, down ? (byte)1 : (byte)0) == 0, Error("set controller button"));
            SDL_JoystickUpdate();
        }

        public void SetHorizontal(short value) =>
            Require(SDL_JoystickSetVirtualAxis(_handle, 0, value) == 0, Error("set left stick axis"));

        public void Disconnect()
        {
            if (!_attached) return;
            if (_handle != 0)
            {
                SDL_JoystickClose(_handle);
                _handle = 0;
            }
            Require(SDL_JoystickDetachVirtual(_index) == 0, Error("detach virtual controller"));
            _attached = false;
        }

        public void Dispose() => Disconnect();

        private static string Error(string operation) => $"{operation}: {Marshal.PtrToStringUTF8(SDL_GetError())}";

        private const string Sdl = "libSDL2-2.0.so.0";

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_JoystickAttachVirtual(int type, int axes, int buttons, int hats);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_JoystickDetachVirtual(int deviceIndex);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint SDL_JoystickOpen(int deviceIndex);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern void SDL_JoystickClose(nint joystick);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_JoystickSetVirtualAxis(nint joystick, int axis, short value);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern int SDL_JoystickSetVirtualButton(nint joystick, int button, byte value);

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern nint SDL_GetError();

        [DllImport(Sdl, CallingConvention = CallingConvention.Cdecl)]
        private static extern void SDL_JoystickUpdate();
    }
}
