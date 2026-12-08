namespace OrbitDefender.Core;

internal sealed class GameFocusPolicy
{
    private bool _discardNextActiveFrame;

    public GameMode Deactivate(GameMode mode)
    {
        _discardNextActiveFrame = true;
        return mode == GameMode.Playing ? GameMode.Paused : mode;
    }

    public bool AllowsUpdate(bool isActive)
    {
        if (!isActive)
        {
            return false;
        }

        if (_discardNextActiveFrame)
        {
            _discardNextActiveFrame = false;
            return false;
        }

        return true;
    }
}
