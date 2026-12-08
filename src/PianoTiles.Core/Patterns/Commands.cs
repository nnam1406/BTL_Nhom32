using PianoTiles.Core.Interfaces;
using PianoTiles.Core.Rules;

namespace PianoTiles.Core.Patterns;

/// <summary>Command: chạm vào một làn.</summary>
public sealed class TapCommand : IGameCommand
{
    public TapCommand(int lane)
    {
        Lane = lane;
    }

    public int Lane { get; }

    public void Execute(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.Tap(Lane);
    }
}

/// <summary>Command: bật/tắt tạm dừng.</summary>
public sealed class TogglePauseCommand : IGameCommand
{
    public void Execute(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        session.TogglePause();
    }
}
