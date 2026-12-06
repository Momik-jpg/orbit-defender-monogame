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
        "WASD ODER STICK  SPACE ODER A SCHIESSEN  P ODER START PAUSE",
        "ENTER P ODER START FORTSETZEN",
        "ENTER ODER A NEUSTART  ESC ODER B MENUE");

    public static ControlPrompts For(bool connected) => connected ? Gamepad : Keyboard;
}
