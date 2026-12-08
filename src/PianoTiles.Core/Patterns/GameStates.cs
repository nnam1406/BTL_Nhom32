using PianoTiles.Core.Entities;
using PianoTiles.Core.Rules;

namespace PianoTiles.Core.Patterns;

/// <summary>State Pattern: giao diện trạng thái ván chơi. GameSession đóng vai Context.</summary>
public interface IGameState
{
    GameState Id { get; }

    void Enter(GameSession session);

    void Update(GameSession session, float deltaTime);

    TapResult Tap(GameSession session, int lane);

    void Pause(GameSession session);

    void Resume(GameSession session);
}

/// <summary>Lớp cơ sở: mặc định mọi hành động không có hiệu lực (tránh bắt buộc cài đặt thừa).</summary>
public abstract class GameStateBase : IGameState
{
    public abstract GameState Id { get; }

    public virtual void Enter(GameSession session)
    {
    }

    public virtual void Update(GameSession session, float deltaTime)
    {
    }

    public virtual TapResult Tap(GameSession session, int lane) => TapResult.Ignored;

    public virtual void Pause(GameSession session)
    {
    }

    public virtual void Resume(GameSession session)
    {
    }
}

public sealed class MenuState : GameStateBase
{
    public override GameState Id => GameState.Menu;
}

public sealed class PlayingState : GameStateBase
{
    public override GameState Id => GameState.Playing;

    public override void Update(GameSession session, float deltaTime) => session.StepPlaying(deltaTime);

    public override TapResult Tap(GameSession session, int lane) => session.ProcessTap(lane);

    public override void Pause(GameSession session) => session.ChangeState(new PausedState());
}

public sealed class PausedState : GameStateBase
{
    public override GameState Id => GameState.Paused;

    public override void Resume(GameSession session) => session.ChangeState(new PlayingState());
}

public sealed class WinState : GameStateBase
{
    public override GameState Id => GameState.Win;
}

public sealed class GameOverState : GameStateBase
{
    public override GameState Id => GameState.GameOver;
}
