using Microsoft.Xna.Framework;
using OrbitDefender.Core;

namespace OrbitDefender.Services;

public interface IInputService
{
    Vector2 MovementDirection { get; }
    bool IsShootPressed { get; }
    bool IsPausePressed { get; }
    bool IsStartPressed { get; }
    bool IsRestartPressed { get; }
    bool IsBackPressed { get; }
    bool ShouldQuit(GameMode mode) => false;

    void Update();
}
