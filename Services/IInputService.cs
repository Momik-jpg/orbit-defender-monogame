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
    bool HasGamepad => false;
    bool ShouldQuit(GameMode mode) => false;
    bool ShouldPauseForControllerLoss(GameMode mode) => false;

    void Update(GameMode mode);
}
