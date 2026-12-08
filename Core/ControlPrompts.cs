namespace OrbitDefender.Core;

public sealed record ControlPrompts(string Start, string Play, string Resume, string GameOver)
{
    private static readonly ControlPrompts Keyboard = new(
        "ENTER START",
        "WASD ODER PFEILE  SPACE SCHIESSEN  P PAUSE",
        "ENTER ODER P FORTSETZEN",
        "ENTER NEUSTART  ESC MENUE");

    private static readonly ControlPrompts Gamepad = new(
        "ENTER ODER A START",
        "WASD/STICK/STEUERKREUZ  SPACE/A SCHIESSEN  P ODER START PAUSE",
        "A ODER START FORTSETZEN  ENTER/P",
        "ENTER ODER A NEUSTART  ESC ODER B MENUE");

    internal const string DisconnectedController = "CONTROLLER GETRENNT";

    internal static string? ForControllerPause(bool disconnectedDuringRun, bool connected)
    {
        if (!disconnectedDuringRun)
        {
            return null;
        }

        return connected ? "CONTROLLER WIEDER VERBUNDEN" : DisconnectedController;
    }

    public static ControlPrompts For(bool connected) => connected ? Gamepad : Keyboard;
}
