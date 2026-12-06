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

    public static ControlPrompts For(bool connected) => connected ? Gamepad : Keyboard;
}
